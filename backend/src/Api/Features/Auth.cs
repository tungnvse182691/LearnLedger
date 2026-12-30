using System.Net.Mail;
using System.Security.Claims;
using Api.Data;
using Api.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Api.Features;

public static class Auth
{
    public record Login(string? Email, string? Password);
    public record Registration(string? Email, string? Password, string? DisplayName);
    public record Address(string? Email);
    public record Verification(string? Email, string? Otp);
    public record Reset(string? Email, string? Otp, string? NewPassword);

    static string? Normalize(string? input)
    {
        if (!InputLimits.Username(input)) return null;
        var email = input!.Trim().ToLowerInvariant();
        return MailAddress.TryCreate(email, out var parsed) && parsed.Address == email &&
            parsed.Host.Contains('.') && !email.Any(char.IsWhiteSpace) ? email : null;
    }

    static bool Strong(string? password) => password is { Length: >= 12 } && InputLimits.Password(password) && !string.IsNullOrWhiteSpace(password);
    static IResult Accepted() => Results.Accepted(value: new { message = "Nếu địa chỉ email phù hợp, bạn sẽ nhận được hướng dẫn từ LearnLedger." });

    public static async Task ValidateSession(CookieValidatePrincipalContext context)
    {
        var db = context.HttpContext.RequestServices.GetRequiredService<LedgerDb>();
        if (!Guid.TryParse(context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ||
            !Guid.TryParse(context.Principal?.FindFirstValue("version"), out var version) ||
            !await db.Users.AnyAsync(u => u.Id == id && u.SessionVersion == version && u.EmailVerified))
            context.RejectPrincipal();
    }

    static object Session(ClaimsPrincipal principal) => new
    {
        authenticated = principal.Identity?.IsAuthenticated == true,
        user = principal.Identity?.IsAuthenticated != true ? null : new
        {
            id = principal.FindFirstValue(ClaimTypes.NameIdentifier),
            email = principal.FindFirstValue(ClaimTypes.Email),
            displayName = principal.Identity.Name,
            emailVerified = true
        }
    };

    public static void MapAuth(this WebApplication app)
    {
        var auth = app.MapGroup("/api/auth");
        auth.MapGet("/me", (HttpContext ctx) => Session(ctx.User)).AllowAnonymous();
        auth.MapPost("/login", SignIn).AllowAnonymous().RequireRateLimiting("login");
        auth.MapPost("/logout", async (HttpContext ctx) =>
        {
            await ctx.SignOutAsync();
            return Results.Ok(new { authenticated = false });
        });
        auth.MapPost("/register", Register).AllowAnonymous().RequireRateLimiting("register");
        auth.MapPost("/verify-email", Verify).AllowAnonymous().RequireRateLimiting("otp");
        auth.MapPost("/reset-password", ResetPassword).AllowAnonymous().RequireRateLimiting("otp");
        foreach (var path in new[] { "resend-verification", "forgot-password" })
            auth.MapPost("/" + path, (Address input, LedgerDb db, TimeProvider clock, IMailSender mail, OtpCodes codes) =>
                Issue(input, path == "forgot-password", db, clock, mail, codes)).AllowAnonymous().RequireRateLimiting(path);
    }

    static async Task<IResult> SignIn(Login login, LedgerDb db, Passwords passwords, LoginGuard guard, HttpContext ctx)
    {
        if (guard.CheckLock(ctx) is { } locked) return locked;
        var email = Normalize(login.Email);
        if (email == null || !InputLimits.Password(login.Password) || string.IsNullOrEmpty(login.Password))
            return InputLimits.Invalid();
        User? user = null;
        var rejection = await guard.CheckAsync(ctx, async () =>
        {
            user = await db.Users.AsNoTracking().SingleOrDefaultAsync(u => u.Email == email);
            return passwords.Verify(user, login.Password);
        });
        if (rejection != null) return rejection;
        var identity = new ClaimsIdentity([
            new Claim(ClaimTypes.NameIdentifier, user!.Id.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.DisplayName),
            new Claim("version", user.SessionVersion.ToString())
        ], CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);
        await ctx.SignInAsync(principal);
        return Results.Ok(Session(principal));
    }

    static async Task<IResult> Register(Registration input, LedgerDb db, Passwords passwords, TimeProvider clock, IMailSender mail, OtpCodes codes)
    {
        var email = Normalize(input.Email);
        if (email == null || !Strong(input.Password) || !InputLimits.Text(input.DisplayName, 100, true))
            return InputLimits.Invalid();
        var now = clock.GetUtcNow();
        var user = new User
        {
            Email = email,
            DisplayName = input.DisplayName!.Trim(),
            CreatedAt = now
        };
        var message = codes.Issue(user, now.UtcDateTime);
        user.PasswordHash = passwords.Hash(user, input.Password!);
        if (await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == email)) return Accepted();
        db.Users.Add(user);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_users_email" })
        { return Accepted(); }
        mail.Send(message);
        return Accepted();
    }

    static async Task<IResult> Issue(Address input, bool reset, LedgerDb db, TimeProvider clock, IMailSender mail, OtpCodes codes)
    {
        var email = Normalize(input.Email);
        if (email == null) return InputLimits.Invalid();
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email && u.EmailVerified == reset);
        var now = clock.GetUtcNow().UtcDateTime;
        // Suppress delivery without revealing whether an address is registered.
        if (user == null || !OtpCodes.CanSend(user, now)) return Accepted();
        var message = codes.Issue(user, now);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Accepted(); }
        mail.Send(message);
        return Accepted();
    }

    static Task<IResult> Verify(Verification input, LedgerDb db, TimeProvider clock, OtpCodes codes, HttpContext ctx) =>
        codes.Redeem(db, Normalize(input.Email), input.Otp, clock, ctx, null);

    static Task<IResult> ResetPassword(Reset input, LedgerDb db, Passwords passwords, TimeProvider clock, OtpCodes codes, HttpContext ctx)
    {
        if (!Strong(input.NewPassword)) return Task.FromResult(InputLimits.Invalid());
        return codes.Redeem(db, Normalize(input.Email), input.Otp, clock, ctx, user =>
        {
            user.PasswordHash = passwords.Hash(user, input.NewPassword!);
            user.SessionVersion = Guid.NewGuid();
        });
    }
}
