using Microsoft.Extensions.Caching.Memory;
using System.Globalization;
using System.Threading.RateLimiting;

namespace Api.Security;

public sealed class LoginGuard(TimeProvider clock) : IDisposable
{
    const int MaxFailures = 5;
    static readonly TimeSpan FailureWindow = TimeSpan.FromMinutes(5);
    static readonly TimeSpan LockDuration = TimeSpan.FromSeconds(10);
    readonly MemoryCache attempts = new(new MemoryCacheOptions { SizeLimit = 4096 });
    readonly Lock gate = new();
    sealed class State
    {
        public int Failures;
        public DateTimeOffset Expires;
        public DateTimeOffset LockedUntil;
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
            // Requests during a lock must not consume the next login's quota.
            o.AddPolicy("login", ctx => ctx.RequestServices.GetRequiredService<LoginGuard>().Remaining(ctx) > TimeSpan.Zero
                ? RateLimitPartition.GetNoLimiter("locked")
                : RateLimitPartition.GetFixedWindowLimiter(Source(ctx),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
            o.AddPolicy("otp", ctx => RateLimitPartition.GetFixedWindowLimiter(Source(ctx),
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 20, Window = TimeSpan.FromMinutes(1) }));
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

    TimeSpan Remaining(HttpContext ctx)
    {
        if (!attempts.TryGetValue<State>(Source(ctx), out var state) || state == null) return TimeSpan.Zero;
        lock (state) return state.LockedUntil - clock.GetUtcNow();
    }

    public IResult? CheckLock(HttpContext ctx)
    {
        var remaining = Remaining(ctx);
        return remaining > TimeSpan.Zero ? Blocked(ctx, remaining, true) : null;
    }

    static IResult Blocked(HttpContext ctx, TimeSpan wait, bool locked = false)
    {
        var retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(wait.TotalSeconds));
        ctx.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
        var message = locked ? $"Nhập sai nhiều lần, thử lại sau {retryAfterSeconds} giây."
            : "Quá nhiều yêu cầu. Vui lòng thử lại sau.";
        return Results.Json(new { message, retryAfterSeconds }, statusCode: 429);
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
                entry.SetSize(1).SetSlidingExpiration(FailureWindow + TimeSpan.FromMinutes(1));
                return new State();
            })!;
        }
        if (Interlocked.Exchange(ref state.Busy, 1) != 0) return Blocked(ctx, TimeSpan.FromSeconds(1));
        try
        {
            var now = clock.GetUtcNow();
            if (now >= state.Expires) state.Failures = 0;
            if (now < state.LockedUntil) return Blocked(ctx, state.LockedUntil - now, true);
            if (await authenticate())
            {
                state.Failures = 0;
                return null;
            }
            if (++state.Failures >= MaxFailures)
            {
                lock (state) state.LockedUntil = clock.GetUtcNow() + LockDuration;
                state.Failures = 0;
                return Blocked(ctx, LockDuration, true);
            }
            state.Expires = clock.GetUtcNow() + FailureWindow;
            return Results.Json(new { message = "Tên đăng nhập hoặc mật khẩu không đúng." }, statusCode: 401);
        }
        finally { Volatile.Write(ref state.Busy, 0); }
    }

    public void Dispose() => attempts.Dispose();
}
