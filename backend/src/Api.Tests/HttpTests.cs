using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;
using static System.Net.HttpStatusCode;

namespace Api.Tests;

public class HttpTests(Xunit.Abstractions.ITestOutputHelper output)
{
    async Task Measure(HttpClient client, params string[] urls)
    {
        const int samples = 30;
        var times = urls.ToDictionary(url => url, _ => new List<double>());
        for (int round = -3; round < samples; round++)
        {
            foreach (var url in urls)
            {
                var start = System.Diagnostics.Stopwatch.GetTimestamp();
                using var response = await client.GetAsync(url);
                var ms = System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                Assert.Equal(OK, response.StatusCode);
                if (round >= 0) times[url].Add(ms);
            }
        }
        foreach (var (url, values) in times)
        {
            values.Sort();
            output.WriteLine($"TIMING {url} n={samples} median={(values[14] + values[15]) / 2:F1} p95={values[28]:F1} ms");
        }
    }

    [Fact]
    public async Task ProductionSessionRequiresHttpsAndSupportsCrossSiteRequests()
    {
        var password = Guid.NewGuid().ToString();
        await using var factory = new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>()
            .WithWebHostBuilder(b =>
            {
                b.UseSetting("environment", "Production");
                b.UseSetting("ADMIN_USERNAME", "tester");
                b.UseSetting("ADMIN_PASSWORD", password);
                b.UseSetting("CREDENTIAL_KEY", Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32)));
                b.UseSetting("CORS_ORIGINS", "https://learnledger-theta.vercel.app");
            });
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://api.example.test"), AllowAutoRedirect = false });
        var redirect = await client.GetAsync("http://api.example.test/api/auth/me");
        Assert.Equal(PermanentRedirect, redirect.StatusCode);
        Assert.Equal("https", redirect.Headers.Location!.Scheme);
        Assert.Equal(OK, (await client.GetAsync("http://api.example.test/health")).StatusCode);
        var login = await client.PostAsJsonAsync("/api/auth/login", new { username = "tester", password });
        Assert.Equal(OK, login.StatusCode);
        Assert.True(login.Headers.Contains("Strict-Transport-Security"));
        Assert.True(login.Headers.Contains("Content-Security-Policy"));
        Assert.Equal("nosniff", login.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("DENY", login.Headers.GetValues("X-Frame-Options").Single());
        Assert.True(login.Headers.CacheControl!.NoStore);
        var cookie = login.Headers.GetValues("Set-Cookie").Single();
        Assert.Equal("__Host-LearnLedger", cookie.Split('=')[0]);
        Assert.True(cookie.Contains("; secure", StringComparison.OrdinalIgnoreCase));
        Assert.True(cookie.Contains("samesite=none", StringComparison.OrdinalIgnoreCase));
        client.DefaultRequestHeaders.Add("Origin", "http://localhost:5173");
        Assert.Equal(Forbidden, (await client.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task CorsRejectsUnknownOrigin()
    {
        await using var factory = new ApiFactory();
        using var client = factory.Start();
        client.DefaultRequestHeaders.Add("Origin", "https://invalid.example");
        Assert.Equal(Forbidden, (await client.GetAsync("/api/auth/me")).StatusCode);
        client.DefaultRequestHeaders.Remove("Origin");
        client.DefaultRequestHeaders.Add("Origin", "https://learnledger-theta.vercel.app");
        var response = await client.GetAsync("/api/auth/me");
        Assert.Equal("https://learnledger-theta.vercel.app", response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task DashboardIncludesOlderOrdersOnlyInAllTimeTotals()
    {
        await using var factory = new ApiFactory();
        using var client = factory.Start();
        var login = await client.PostAsJsonAsync("/api/auth/login", new { username = "tester", password = factory.Password });
        Assert.Equal(OK, login.StatusCode);
        var customer = await client.PostAsJsonAsync("/api/customers", new { name = "Dashboard QA" });
        var customerId = (await customer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var today = Api.Features.Dashboard.Today(factory.Clock);
        foreach (int offset in new[] { -12, -6, -5, 0 })
        {
            var order = new
            {
                customerId,
                courseName = "QA",
                receivedDate = today.AddMonths(offset),
                deadline = today,
                status = "dang-lam",
                paymentStatus = "da-coc",
                paidAmount = 200,
                price = 500,
                otherCost = 50
            };
            Assert.Equal(Created, (await client.PostAsJsonAsync("/api/orders", order)).StatusCode);
        }
        var summary = await client.GetFromJsonAsync<JsonElement>("/api/dashboard/summary");
        Assert.Equal(1800, summary.GetProperty("allProfit").GetInt64());
        Assert.Equal(1200, summary.GetProperty("due").GetInt64());
        Assert.Equal(4, summary.GetProperty("working").GetInt32());
        var months = summary.GetProperty("months").EnumerateArray().ToArray();
        Assert.Equal(6, months.Length);
        Assert.Equal(900, months.Sum(m => m.GetProperty("profit").GetInt64()));
        Assert.Equal(300, months[0].GetProperty("due").GetInt64());
        Assert.Equal(300, months[^1].GetProperty("due").GetInt64());
    }

    [Fact]
    public async Task AllEndpoints()
    {
        // Live mode is opt-in and only targets a local Kestrel server with an empty ledger.
        await using var factory = new ApiFactory();
        bool live = Environment.GetEnvironmentVariable("LEARNLEDGER_LIVE_TEST") == "1";
        await using var server = new Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory<Program>();
        if (live) server.UseKestrel(0);
        using var client = live ? server.CreateClient() : factory.Start();
        var username = live ? Environment.GetEnvironmentVariable("ADMIN_USERNAME") : "tester";
        var password = live ? Environment.GetEnvironmentVariable("ADMIN_PASSWORD") : factory.Password;
        var sample = Guid.NewGuid().ToString("N");
        const string customers = "/api/customers", credentials = "/api/credentials", orders = "/api/orders",
            dashboard = "/api/dashboard/summary", me = "/api/auth/me", login = "/api/auth/login";
        async Task<JsonElement> Read(HttpResponseMessage r, HttpStatusCode status = OK)
        {
            Assert.Equal(status, r.StatusCode);
            return await r.Content.ReadFromJsonAsync<JsonElement>();
        }
        async Task<JsonElement> Get(string url) => await Read(await client.GetAsync(url));
        async Task<Guid> Add(string url, object body)
        {
            var saved = await Read(await client.PostAsJsonAsync(url, body), Created);
            Assert.False(saved.TryGetProperty("password", out _));
            return saved.GetProperty("id").GetGuid();
        }
        async Task Delete(string url)
        {
            Assert.Equal(NoContent, (await client.DeleteAsync(url)).StatusCode);
            Assert.Equal(NotFound, (await client.DeleteAsync(url)).StatusCode);
        }
        async Task CheckTotals(long paid)
        {
            var summary = await Get(dashboard);
            var current = summary.GetProperty("current");
            Assert.Equal(6, summary.GetProperty("months").GetArrayLength());
            Assert.Equal(500000, current.GetProperty("revenue").GetInt64());
            Assert.Equal(120000, current.GetProperty("tool").GetInt64());
            Assert.Equal(380000, current.GetProperty("profit").GetInt64());
            Assert.Equal(380000, summary.GetProperty("allProfit").GetInt64());
            Assert.Equal(paid, current.GetProperty("paid").GetInt64());
            Assert.Equal(500000 - paid, summary.GetProperty("due").GetInt64());
            Assert.Equal(1, current.GetProperty("done").GetInt32());
            Assert.Equal(0, summary.GetProperty("urgent").GetArrayLength());
        }
        Assert.Equal(OK, (await client.GetAsync("/health")).StatusCode);
        Assert.False((await Get(me)).GetProperty("authenticated").GetBoolean());
        foreach (var url in new[] { customers, credentials, orders, dashboard, $"{credentials}/{Guid.NewGuid()}/password" })
            Assert.Equal(Unauthorized, (await client.GetAsync(url)).StatusCode);
        Assert.Equal(Unauthorized, (await client.PostAsJsonAsync(login, new { username, password = sample })).StatusCode);
        var signed = await client.PostAsJsonAsync(login, new { username, password });
        Assert.Equal(OK, signed.StatusCode);
        Assert.True(signed.Headers.GetValues("Set-Cookie").Single().Contains("httponly", StringComparison.OrdinalIgnoreCase));
        Assert.True((await Get(me)).GetProperty("authenticated").GetBoolean());
        foreach (var url in new[] { customers, credentials, orders }) Assert.Equal(0, (await Get(url)).GetArrayLength());

        var customer = new { name = "LL-QA-" + sample, note = "integration-test" };
        var customerId = await Add(customers, customer);
        var detail = $"{customers}/{customerId}";
        var edited = await Read(await client.PutAsJsonAsync(detail, new { customer.name, customer.note, contact = "QA" }));
        Assert.Equal("QA", edited.GetProperty("contact").GetString());
        var account = new { customerId, username = "qa-" + sample, password = sample };
        var credentialId = await Add(credentials, account);
        var credential = $"{credentials}/{credentialId}";
        var passwordPath = credential + "/password";
        Assert.True((await Get(passwordPath)).GetProperty("password").GetString() == sample);
        var changed = Guid.NewGuid().ToString();
        await Read(await client.PutAsJsonAsync(credential, new { customerId, account.username, note = "QA" }));
        Assert.True((await Get(passwordPath)).GetProperty("password").GetString() == sample);
        await Read(await client.PutAsJsonAsync(credential, new { customerId, account.username, password = changed }));
        Assert.True((await Get(passwordPath)).GetProperty("password").GetString() == changed);
        foreach (var row in new[] { (await Get(credentials))[0], (await Get(detail)).GetProperty("credentials")[0] })
        {
            Assert.False(row.TryGetProperty("password", out _));
            Assert.False(row.TryGetProperty("passwordCiphertext", out _));
            Assert.Equal("Coursera", row.GetProperty("platform").GetString());
        }
        var today = DateOnly.FromDateTime(DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).DateTime);
        var order = new
        {
            customerId,
            credentialId = credentialId.ToString(),
            courseName = "QA-" + sample,
            price = 500000,
            toolCost = 120000,
            otherCost = 0,
            status = "xong",
            paymentStatus = "chua-thu",
            paidAmount = 0,
            receivedDate = today,
            deadline = today.AddDays(7),
            completedDate = ""
        };
        var id = await Add(orders, order);
        var path = $"{orders}/{id}";
        Assert.Equal(1, (await Get(detail)).GetProperty("orders").GetArrayLength());
        await CheckTotals(0);
        if (live && Environment.GetEnvironmentVariable("LEARNLEDGER_TIMING") == "1")
            await Measure(client, dashboard, customers, credentials, orders);
        var deposit = order with { paymentStatus = "da-coc", paidAmount = 200000 };
        foreach (var invalid in new[] { 0, -1, 500000, 500001 })
        {
            var error = await Read(await client.PutAsJsonAsync(path, deposit with { paidAmount = invalid }), BadRequest);
            Assert.True(error.GetProperty("message").GetString()!.Length > 0);
        }
        await Read(await client.PutAsJsonAsync(path, deposit));
        await CheckTotals(200000);
        await Read(await client.PutAsJsonAsync(path, order with { paymentStatus = "da-thu-du", paidAmount = 500000 }));
        await CheckTotals(500000);
        await Read(await client.PutAsJsonAsync(path, order with { status = "dang-lam" }));
        var working = await Get(dashboard);
        Assert.Equal(1, working.GetProperty("working").GetInt32());
        Assert.Equal(1, working.GetProperty("urgent").GetArrayLength());
        await Read(await client.PutAsJsonAsync(path, order with { status = "huy" }));
        Assert.Equal(0, (await Get(dashboard)).GetProperty("allProfit").GetInt64());
        await Delete(credential);
        Assert.Equal(NotFound, (await client.GetAsync(passwordPath)).StatusCode);
        Assert.Equal(NotFound, (await client.PutAsJsonAsync(credential, account)).StatusCode);
        Assert.Equal(JsonValueKind.Null, (await Get(orders))[0].GetProperty("credentialId").ValueKind);
        await Delete(path);
        Assert.Equal(NotFound, (await client.PutAsJsonAsync(path, order)).StatusCode);
        Assert.Equal(0, (await Get(orders)).GetArrayLength());
        var second = await Add(credentials, account);
        var previous = today.AddMonths(-1);
        await Add(orders, order with { credentialId = "", receivedDate = previous });
        Assert.Equal(380000, (await Get(dashboard)).GetProperty("previous").GetProperty("profit").GetInt64());
        await Delete(detail);
        Assert.Equal(NotFound, (await client.GetAsync(detail)).StatusCode);
        Assert.Equal(NotFound, (await client.PutAsJsonAsync(detail, customer)).StatusCode);
        Assert.Equal(NotFound, (await client.GetAsync($"{credentials}/{second}/password")).StatusCode);
        foreach (var url in new[] { customers, credentials, orders }) Assert.Equal(0, (await Get(url)).GetArrayLength());
        Assert.Equal(0, (await Get(dashboard)).GetProperty("due").GetInt64());
        await Read(await client.PostAsync("/api/auth/logout", null));
        Assert.False((await Get(me)).GetProperty("authenticated").GetBoolean());
        Assert.Equal(Unauthorized, (await client.GetAsync(customers)).StatusCode);
    }
}
