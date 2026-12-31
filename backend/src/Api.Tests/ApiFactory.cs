using Api.Security;
using Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Security.Cryptography;
using Microsoft.Extensions.Logging;

namespace Api.Tests;

sealed class ApiFactory(bool production = false, bool live = false, bool missingKey = false, bool gmail = false, string? pickup = null, string? sessionKey = null, string? sqlite = null) : WebApplicationFactory<Program>
{
    readonly SqliteConnection connection = new(sqlite ?? "Data Source=:memory:");
    public readonly Inbox Inbox = new();
    public static string NewEmail() => $"ll-qa-{Guid.NewGuid():N}@example.invalid";
    public readonly string Email = live ? NewEmail() : "tester@example.invalid";
    public readonly string Password = Guid.NewGuid().ToString();
    public readonly string Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    public readonly string Connection = $"Host=localhost;Database=qa;Username=qa;Password={Guid.NewGuid():N}";
    public readonly TestClock Clock = new();
    public readonly TestLogs Logs = new();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(production ? "Production" : "Development");
        builder.UseSetting("RESEND_API_KEY", production && !missingKey ? Guid.NewGuid().ToString("N") : "");
        builder.UseSetting("RESEND_FROM", "LearnLedger <mail@example.invalid>");
        builder.UseSetting("GMAIL_USERNAME", gmail ? "sender@example.invalid" : "");
        builder.UseSetting("GMAIL_APP_PASSWORD", gmail ? Guid.NewGuid().ToString("N") : "");
        builder.UseSetting("CREDENTIAL_KEY", Key);
        builder.UseSetting("DATA_PROTECTION_KEY", sessionKey ?? Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        if (!live) builder.UseSetting("DATABASE_URL", Connection);
        builder.ConfigureLogging(log => log.AddProvider(Logs));
        builder.UseSetting("CORS_ORIGINS", production ? "https://learnledger-theta.vercel.app" : "https://learnledger-theta.vercel.app,http://localhost:5173");
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<TimeProvider>(Clock);
            services.AddSingleton<IMailSender>(pickup == null ? Inbox : new LocalMail(pickup));
            if (live) return;
            services.RemoveAll<IDbContextOptionsConfiguration<LedgerDb>>();
            connection.Open();
            services.AddDbContext<LedgerDb>(o => o.UseSqlite(connection));
        });
    }

    public HttpClient Start()
    {
        if (live) UseKestrel(0);
        var client = production ? CreateClient(new() { BaseAddress = new Uri("https://api.example.test"), AllowAutoRedirect = false }) : CreateClient();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<LedgerDb>();
        if (!live) db.Database.EnsureCreated();
        var user = new User { Email = Email, DisplayName = "QA", EmailVerified = true };
        user.PasswordHash = scope.ServiceProvider.GetRequiredService<Passwords>().Hash(user, Password);
        db.Users.Add(user);
        db.SaveChanges();
        return client;
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await connection.DisposeAsync();
    }
}

sealed class TestClock : TimeProvider
{
    readonly DateTimeOffset start = DateTimeOffset.UtcNow;
    public TimeSpan Offset { get; set; }
    public override DateTimeOffset GetUtcNow() => start + Offset;
}

sealed class TestLogs : ILoggerProvider, ILogger
{
    public readonly System.Collections.Concurrent.ConcurrentQueue<string> Messages = new();
    public ILogger CreateLogger(string categoryName) => this;
    public bool IsEnabled(LogLevel logLevel) => true;
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
    public void Dispose() { }
    public void Log<TState>(LogLevel level, EventId id, TState state, Exception? error, Func<TState, Exception?, string> format)
        => Messages.Enqueue(format(state, error) + error);
}

sealed class Inbox : IMailSender
{
    public readonly System.Collections.Concurrent.ConcurrentQueue<AccountMail> Messages = new();
    public void Send(AccountMail mail) => Messages.Enqueue(mail);
    public string Code(string email) => Messages.Last(m => m.To == email).Code;
}
