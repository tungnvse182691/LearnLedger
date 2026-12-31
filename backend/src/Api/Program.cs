using Api.Data;
using Api.Features;
using Api.Security;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);
Transport.Configure(builder);
// Only emit controlled event templates. Framework diagnostics can include URLs,
// request headers, model binding values, database host names or exception text.
builder.Services.PostConfigure<LoggerFilterOptions>(options =>
{
    options.Rules.Clear();
    options.MinLevel = LogLevel.None;
    options.Rules.Add(new LoggerFilterRule(null, "LearnLedger.", LogLevel.Information, null));
});
string Required(string name) => !string.IsNullOrWhiteSpace(builder.Configuration[name])
    ? builder.Configuration[name]! : throw new InvalidOperationException($"Thiếu {name}.");

var dev = builder.Environment.IsDevelopment();
if (Environment.GetEnvironmentVariable("PORT") is { } port)
    builder.WebHost.UseUrls($"http://0.0.0.0:{int.Parse(port)}");

var origins = Required("CORS_ORIGINS").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
foreach (var origin in origins)
{
    if (origin == "https://learnledger-theta.vercel.app") continue;
    if (!dev || !Uri.TryCreate(origin, UriKind.Absolute, out var uri) || uri.Host != "localhost" ||
        uri.Scheme is not ("http" or "https") || uri.GetLeftPart(UriPartial.Authority) != origin)
        throw new InvalidOperationException("CORS_ORIGINS không hợp lệ.");
}
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins(origins).AllowCredentials()
    .WithMethods("GET", "POST", "PUT", "DELETE").WithHeaders("Content-Type")));
builder.Services.AddHttpContextAccessor();
builder.Services.AddSingleton<Passwords>();
AccountMail.Configure(builder);
builder.Services.AddSingleton(new OtpCodes(Required("CREDENTIAL_KEY")));
builder.Services.AddSingleton(new CredentialCipher(Required("CREDENTIAL_KEY")));
builder.Services.AddSingleton(TimeProvider.System);
var sessions = new SessionProtector(Required("DATA_PROTECTION_KEY"))
    .CreateProtector("LearnLedger.Cookie.v1." + builder.Environment.EnvironmentName);
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(o =>
{
    o.Cookie.Name = dev ? "LearnLedger" : "__Host-LearnLedger";
    o.TicketDataFormat = new TicketDataFormat(sessions);
    o.Cookie.HttpOnly = true;
    o.Cookie.Path = "/";
    o.Cookie.SecurePolicy = dev ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
    o.Cookie.SameSite = dev ? SameSiteMode.Lax : SameSiteMode.None;
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = false;
    o.Events.OnValidatePrincipal = Auth.ValidateSession;
    o.Events.OnRedirectToLogin = ctx => { ctx.Response.StatusCode = 401; return Task.CompletedTask; };
    o.Events.OnRedirectToAccessDenied = ctx => { ctx.Response.StatusCode = 403; return Task.CompletedTask; };
});
builder.Services.AddAuthorization(o =>
{
    o.DefaultPolicy = new AuthorizationPolicyBuilder().RequireAuthenticatedUser()
        .RequireClaim(System.Security.Claims.ClaimTypes.NameIdentifier).Build();
    o.FallbackPolicy = o.DefaultPolicy;
});
LoginGuard.Configure(builder.Services);
builder.Services.AddDbContext<LedgerDb>(o =>
{
    var db = new NpgsqlConnectionStringBuilder(Required("DATABASE_URL"));
    db.IncludeErrorDetail = false;
    db.LogParameters = false;
    if (db.Host?.EndsWith(".supabase.com", StringComparison.OrdinalIgnoreCase) == true ||
        db.Host?.EndsWith(".supabase.co", StringComparison.OrdinalIgnoreCase) == true)
    {
        db.SslMode = SslMode.VerifyFull;
        db.RootCertificate ??= Path.Combine(AppContext.BaseDirectory, "supabase-ca.crt");
    }
    o.UseNpgsql(db.ConnectionString, opt => opt.MigrationsHistoryTable("__EFMigrationsHistory", "learnledger"));
});
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.MaxDepth = 12;
    o.SerializerOptions.AllowDuplicateProperties = false;
    o.SerializerOptions.Converters.Add(new OptionalValue<Guid>());
    o.SerializerOptions.Converters.Add(new OptionalValue<DateOnly>());
});
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);
var app = builder.Build();
var audit = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("LearnLedger.Security");
app.UseTransport();
app.UseCors();
app.Use(async (ctx, next) =>
{
    var origin = ctx.Request.Headers.Origin;
    if (origin.Count > 0 && !origins.Contains(origin.ToString()))
    {
        ctx.Response.StatusCode = 403;
        return;
    }
    if (ctx.Request.ContentLength > InputLimits.MaxBody)
    {
        ctx.Response.StatusCode = 413;
        return;
    }
    try
    {
        await next();
        if (ctx.Response.StatusCode is 401 or 429 && ctx.Request.Path == "/api/auth/login")
            audit.LogWarning("Đăng nhập bị từ chối ({Status})", ctx.Response.StatusCode);
    }
    catch (BadHttpRequestException ex) when (ex.StatusCode == 413)
    {
        ctx.Response.StatusCode = 413;
    }
    catch (BadHttpRequestException)
    {
        await Results.BadRequest(new { message = "Dữ liệu không hợp lệ. Kiểm tra số tiền, mã và ngày tháng." }).ExecuteAsync(ctx);
    }
    catch (DbUpdateConcurrencyException) { ctx.Response.StatusCode = 404; }
    catch (Exception ex) when (ex.GetBaseException() is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure })
    {
        await Results.Conflict(new { message = "Dữ liệu vừa thay đổi. Vui lòng tải lại và thử lại." }).ExecuteAsync(ctx);
    }
    catch (Exception ex) when (!ctx.Response.HasStarted && !ctx.RequestAborted.IsCancellationRequested)
    {
        audit.LogError("Lỗi xử lý {TraceId} ({ErrorType})", ctx.TraceIdentifier, ex.GetType().Name);
        await Results.Json(new { message = "Không thể xử lý yêu cầu." }, statusCode: 500).ExecuteAsync(ctx);
    }
});
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();
app.MapAuth();
var api = app.MapGroup("/api").RequireAuthorization();
api.MapCustomers();
api.MapCredentials();
api.MapOrders();
api.MapDashboard();
app.Run();

public partial class Program;
