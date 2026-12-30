using Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Security.Cryptography;

namespace Api.Tests;

sealed class ApiFactory : WebApplicationFactory<Program>
{
    readonly SqliteConnection connection = new("Data Source=:memory:");
    public readonly string Password = Guid.NewGuid().ToString();
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ADMIN_USERNAME", "tester");
        builder.UseSetting("ADMIN_PASSWORD", Password);
        builder.UseSetting("CREDENTIAL_KEY", Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
        builder.UseSetting("CORS_ORIGINS", "https://learnledger-theta.vercel.app,http://localhost:5173");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IDbContextOptionsConfiguration<LedgerDb>>();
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
