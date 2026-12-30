using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Api.Features;

public static class Auth
{
    public record Login(string? Username, string? Password);

    public static void MapAuth(this WebApplication app)
    {
        var auth = app.MapGroup("/api/auth");
        auth.MapGet("/me", (HttpContext ctx) => new { authenticated = ctx.User.Identity?.IsAuthenticated == true });
        auth.MapPost("/login", async (Login login, Security.Admin admin, HttpContext ctx) =>
        {
            if (!admin.Verify(login.Username, login.Password)) return Results.Unauthorized();
            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, admin.Name)], CookieAuthenticationDefaults.AuthenticationScheme);
            await ctx.SignInAsync(new ClaimsPrincipal(identity));
            return Results.Ok(new { authenticated = true });
        }).RequireRateLimiting("login");
        auth.MapPost("/logout", async (HttpContext ctx) =>
        {
            await ctx.SignOutAsync();
            return Results.Ok(new { authenticated = false });
        });
    }
}
