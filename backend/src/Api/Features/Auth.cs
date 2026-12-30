using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Api.Security;

namespace Api.Features;

public static class Auth
{
    public record Login(string? Username, string? Password);

    public static void MapAuth(this WebApplication app)
    {
        var auth = app.MapGroup("/api/auth");
        auth.MapGet("/me", (HttpContext ctx) => new { authenticated = ctx.User.Identity?.IsAuthenticated == true }).AllowAnonymous();
        auth.MapPost("/login", async (Login login, Admin admin, LoginGuard guard, HttpContext ctx) =>
        {
            if (!InputLimits.Username(login.Username) || !InputLimits.Password(login.Password) || string.IsNullOrEmpty(login.Password))
                return InputLimits.Invalid();
            var rejection = guard.Check(ctx, admin, login.Username, login.Password);
            if (rejection != null) return rejection;
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, admin.Name)], CookieAuthenticationDefaults.AuthenticationScheme);
            await ctx.SignInAsync(new ClaimsPrincipal(identity));
            return Results.Ok(new { authenticated = true });
        }).AllowAnonymous().RequireRateLimiting("login");
        auth.MapPost("/logout", async (HttpContext ctx) =>
        {
            await ctx.SignOutAsync();
            return Results.Ok(new { authenticated = false });
        });
    }
}
