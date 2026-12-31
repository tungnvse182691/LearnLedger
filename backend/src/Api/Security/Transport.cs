using Microsoft.AspNetCore.HttpOverrides;
using System.Net;

namespace Api.Security;

public static class Transport
{
    public static void Configure(WebApplicationBuilder builder)
    {
        builder.WebHost.ConfigureKestrel(k =>
        {
            k.AddServerHeader = false;
            k.Limits.MaxRequestBodySize = InputLimits.MaxBody;
        });
        builder.Services.AddHsts(o => o.MaxAge = TimeSpan.FromDays(365));
        builder.Services.AddHttpsRedirection(o =>
        {
            o.HttpsPort = 443;
            o.RedirectStatusCode = StatusCodes.Status308PermanentRedirect;
        });
        builder.Services.Configure<ForwardedHeadersOptions>(o =>
        {
            o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            o.ForwardLimit = 1;
            foreach (var proxy in (builder.Configuration["TRUSTED_PROXIES"] ?? "").Split(',',
                StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))
                o.KnownProxies.Add(IPAddress.Parse(proxy));
        });
    }

    public static void UseTransport(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment())
        {
            app.UseForwardedHeaders();
            // Render enforces HTTPS at its edge and forwards plain HTTP to Kestrel.
            // Scope this to the provider-assigned public host, never arbitrary forwarded IPs.
            var renderHost = app.Configuration["RENDER_EXTERNAL_HOSTNAME"];
            if (app.Configuration["RENDER"] == "true" &&
                renderHost?.EndsWith(".onrender.com", StringComparison.OrdinalIgnoreCase) == true)
            {
                app.Use((ctx, next) =>
                {
                    if (string.Equals(ctx.Request.Host.Host, renderHost, StringComparison.OrdinalIgnoreCase))
                        ctx.Request.Scheme = Uri.UriSchemeHttps;
                    return next(ctx);
                });
            }
            app.UseHsts();
            // Keep Render's unauthenticated liveness check reachable on the internal HTTP port.
            app.UseWhen(ctx => ctx.Request.Path != "/health", branch => branch.UseHttpsRedirection());
        }
        app.Use(async (ctx, next) =>
        {
            var headers = ctx.Response.Headers;
            headers.CacheControl = "no-store";
            headers.XContentTypeOptions = "nosniff";
            headers.XFrameOptions = "DENY";
            headers.ContentSecurityPolicy = "default-src 'none'; frame-ancestors 'none'; base-uri 'none'";
            headers["Referrer-Policy"] = "no-referrer";
            headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=()";
            await next();
        });
    }
}
