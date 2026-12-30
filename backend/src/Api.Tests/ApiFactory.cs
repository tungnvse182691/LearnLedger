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

sealed class ApiFactory : WebApplicationFactory<Program>
{
    readonly SqliteConnection connection = new("Data Source=:memory:");
    public readonly string Password = Guid.NewGuid().ToString();
    public readonly string Key = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    public readonly string Connection = $"Host=localhost;Database=qa;Username=qa;Password={Guid.NewGuid():N}";
    public readonly TestClock Clock = new();
    public readonly TestLogs Logs = new();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ADMIN_USERNAME", "tester");
        builder.UseSetting("ADMIN_PASSWORD", Password);
        builder.UseSetting("CREDENTIAL_KEY", Key);
        builder.UseSetting("DATABASE_URL", Connection);
        builder.ConfigureLogging(log => log.AddProvider(Logs));
        builder.UseSetting("CORS_ORIGINS", "https://learnledger-theta.vercel.app,http://localhost:5173");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<LedgerDb>>();
            services.AddSingleton<TimeProvider>(Clock);
            connection.Open();
            services.AddDbContext<LedgerDb>(o => o.UseSqlite(connection));
        });
    }

    public HttpClient Start()
    {
        var client = CreateClient(new() { AllowAutoRedirect = false });
        using var scope = Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<LedgerDb>().Database.EnsureCreated();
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
    public TimeSpan Offset { get; set; }
    public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow + Offset;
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
