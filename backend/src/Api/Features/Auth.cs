using System.Net.Mail;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Api.Data;
using Api.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Api.Features;

public static class Auth
{
    public record Login(string? Email, string? Password);
    public record Registration(string? Email, string? Password, string? DisplayName);
    public record Address(string? Email);
    public record Verification(string? Token);
    public record Reset(string? Token, string? NewPassword);

    static string? Normalize(string? input)
    {
        if (!InputLimits.Username(input)) return null;
        var email = input!.Trim().ToLowerInvariant();
        return MailAddress.TryCreate(email, out var parsed) && parsed.Address == email &&
            parsed.Host.Contains('.') && !email.Any(char.IsWhiteSpace) ? email : null;
    }

    static bool Strong(string? password) => password is { Length: >= 12 } && InputLimits.Password(password) && !string.IsNullOrWhiteSpace(password);
    static string NewToken() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
    static string? Digest(string? token) => token is { Length: 43 } && token.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_')
        ? Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(token))) : null;
    static IResult Accepted() => Results.Accepted(value: new { message = "Nếu địa chỉ email phù hợp, bạn sẽ nhận được hướng dẫn từ LearnLedger." });
    static IResult Consumed(int rows) => rows == 1 ? Results.NoContent() :
        Results.BadRequest(new { message = "Liên kết không hợp lệ hoặc đã hết hạn." });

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
        auth.MapPost("/verify-email", Verify).AllowAnonymous();
        auth.MapPost("/reset-password", ResetPassword).AllowAnonymous();
        foreach (var path in new[] { "resend-verification", "forgot-password" })
            auth.MapPost("/" + path, (Address input, LedgerDb db, TimeProvider clock, IMailSender mail, LinkOrigin origin) =>
                Issue(input, path == "forgot-password", db, clock, mail, origin)).AllowAnonymous().RequireRateLimiting(path);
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

    static AccountMail Message(string email, string token, LinkOrigin origin, bool reset) =>
        new(email, reset ? "Đặt lại mật khẩu LearnLedger" : "Xác thực email LearnLedger",
            origin.Url + (reset ? "/dat-lai-mat-khau" : "/xac-thuc-email") + "#token=" + token,
            reset ? "30 phút" : "24 giờ");

    static async Task<IResult> Register(Registration input, LedgerDb db, Passwords passwords, TimeProvider clock, IMailSender mail, LinkOrigin origin)
    {
        var email = Normalize(input.Email);
        if (email == null || !Strong(input.Password) || !InputLimits.Text(input.DisplayName, 100, true))
            return InputLimits.Invalid();
        var token = NewToken();
        var now = clock.GetUtcNow();
        var user = new User
        {
            Email = email,
            DisplayName = input.DisplayName!.Trim(),
            CreatedAt = now,
            VerificationHash = Digest(token),
            VerificationExpiresAt = now.UtcDateTime.AddHours(24)
        };
        user.PasswordHash = passwords.Hash(user, input.Password!);
        if (await db.Users.IgnoreQueryFilters().AnyAsync(u => u.Email == email)) return Accepted();
        db.Users.Add(user);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "IX_users_email" })
        { return Accepted(); }
        mail.Send(Message(email, token, origin, false));
        return Accepted();
    }

    static async Task<IResult> Issue(Address input, bool reset, LedgerDb db, TimeProvider clock, IMailSender mail, LinkOrigin origin)
    {
        var email = Normalize(input.Email);
        if (email == null) return InputLimits.Invalid();
        var token = NewToken();
        var hash = Digest(token);
        var now = clock.GetUtcNow().UtcDateTime;
        var users = db.Users.Where(u => u.Email == email && u.EmailVerified == reset);
        var count = reset
            ? await users.ExecuteUpdateAsync(s => s.SetProperty(u => u.ResetHash, hash).SetProperty(u => u.ResetExpiresAt, now.AddMinutes(30)))
            : await users.ExecuteUpdateAsync(s => s.SetProperty(u => u.VerificationHash, hash).SetProperty(u => u.VerificationExpiresAt, now.AddHours(24)));
        if (count == 1) mail.Send(Message(email, token, origin, reset));
        return Accepted();
    }

    static async Task<IResult> Verify(Verification input, LedgerDb db, TimeProvider clock)
    {
        var hash = Digest(input.Token);
        if (hash == null) return Consumed(0);
        var now = clock.GetUtcNow().UtcDateTime;
        return Consumed(await db.Users.Where(u => !u.EmailVerified && u.VerificationHash == hash && u.VerificationExpiresAt > now)
            .ExecuteUpdateAsync(s => s.SetProperty(u => u.EmailVerified, true)
                .SetProperty(u => u.VerificationHash, (string?)null).SetProperty(u => u.VerificationExpiresAt, (DateTime?)null)));
    }

    static async Task<IResult> ResetPassword(Reset input, LedgerDb db, Passwords passwords, TimeProvider clock)
    {
        if (!Strong(input.NewPassword)) return InputLimits.Invalid();
        var hash = Digest(input.Token);
        if (hash == null) return Consumed(0);
        var candidates = db.Users.Where(u => u.EmailVerified && u.ResetHash == hash);
        var now = clock.GetUtcNow().UtcDateTime;
        var user = await candidates.AsNoTracking().SingleOrDefaultAsync(u => u.ResetExpiresAt > now);
        if (user == null) return Consumed(0);
        var password = passwords.Hash(user, input.NewPassword!);
        var version = Guid.NewGuid();
        now = clock.GetUtcNow().UtcDateTime;
        return Consumed(await candidates.Where(u => u.ResetExpiresAt > now).ExecuteUpdateAsync(s =>
            s.SetProperty(u => u.PasswordHash, password).SetProperty(u => u.SessionVersion, version)
             .SetProperty(u => u.ResetHash, (string?)null).SetProperty(u => u.ResetExpiresAt, (DateTime?)null)));
    }
}
