using Microsoft.Extensions.Caching.Memory;
using System.Globalization;
using System.Threading.RateLimiting;

namespace Api.Security;

public sealed class LoginGuard(TimeProvider clock) : IDisposable
{
    const int MaxFailures = 5;
    static readonly TimeSpan Window = TimeSpan.FromMinutes(5);
    readonly MemoryCache attempts = new(new MemoryCacheOptions { SizeLimit = 4096 });
    readonly Lock gate = new();
    sealed class State
    {
        public int Failures;
        public DateTimeOffset Expires;
        public int Busy;
    }

    static string Source(HttpContext ctx)
    {
        var ip = ctx.Connection.RemoteIpAddress;
        return ip?.IsIPv4MappedToIPv6 == true ? ip.MapToIPv4().ToString() : ip?.ToString() ?? "local";
    }

    public static void Configure(IServiceCollection services)
    {
        services.AddSingleton<LoginGuard>();
        services.AddRateLimiter(o =>
        {
            o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            o.AddPolicy("login", ctx => RateLimitPartition.GetFixedWindowLimiter(Source(ctx),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
            foreach (var policy in new[] { "register", "resend-verification", "forgot-password" })
                o.AddPolicy(policy, ctx => RateLimitPartition.GetFixedWindowLimiter(policy + Source(ctx),
                    _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
            o.OnRejected = async (context, _) =>
            {
                if (!context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var wait)) wait = TimeSpan.FromMinutes(1);
                await Blocked(context.HttpContext, wait).ExecuteAsync(context.HttpContext);
            };
        });
    }

    static IResult Blocked(HttpContext ctx, TimeSpan wait)
    {
        ctx.Response.Headers.RetryAfter = Math.Max(1, Math.Ceiling(wait.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
        return Results.Json(new { message = "Quá nhiều yêu cầu. Vui lòng thử lại sau." }, statusCode: 429);
    }

    public async Task<IResult?> CheckAsync(HttpContext ctx, Func<Task<bool>> authenticate)
    {
        var source = Source(ctx);
        State state;
        lock (gate)
        {
            // Serialize creation only. Never hold a shared lock while computing PBKDF2.
            state = attempts.GetOrCreate(source, entry =>
            {
                entry.SetSize(1).SetSlidingExpiration(Window + TimeSpan.FromMinutes(1));
                return new State();
            })!;
        }
        if (Interlocked.Exchange(ref state.Busy, 1) != 0) return Blocked(ctx, TimeSpan.FromSeconds(1));
        try
        {
            var now = clock.GetUtcNow();
            if (now >= state.Expires) state.Failures = 0;
            if (state.Failures >= MaxFailures) return Blocked(ctx, state.Expires - now);
            if (await authenticate())
            {
                state.Failures = 0;
                return null;
            }
            state.Expires = clock.GetUtcNow() + Window;
            state.Failures++;
            if (state.Failures >= MaxFailures) return Blocked(ctx, Window);
            return Results.Json(new { message = "Tên đăng nhập hoặc mật khẩu không đúng." }, statusCode: 401);
        }
        finally { Volatile.Write(ref state.Busy, 0); }
    }

    public void Dispose() => attempts.Dispose();
}
