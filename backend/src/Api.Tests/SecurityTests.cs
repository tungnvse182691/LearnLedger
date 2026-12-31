using System.Net.Http.Json;
using System.Text.Json;
using static System.Net.HttpStatusCode;
using Xunit;

namespace Api.Tests;

public class SecurityTests
{
    const string Login = "/api/auth/login";
    static Task<HttpResponseMessage> SignIn(HttpClient client, string password, string email = "tester@example.invalid") =>
        client.PostAsJsonAsync(Login, new { email, password });

    [Fact]
    public async Task SessionSurvivesNewHostAndRejectsRotatedKey()
    {
        var key = Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32));
        var sqlite = $"Data Source={Guid.NewGuid():N};Mode=Memory;Cache=Shared;Pooling=False";
        await using var keeper = new Microsoft.Data.Sqlite.SqliteConnection(sqlite);
        await keeper.OpenAsync();
        string cookie;
        Guid id;
        await using (var first = new ApiFactory(sessionKey: key, sqlite: sqlite))
        {
            using var client = first.Start();
            var login = await SignIn(client, first.Password);
            Assert.Equal(OK, login.StatusCode);
            id = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("user").GetProperty("id").GetGuid();
            cookie = login.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
        }
        foreach (var sameKey in new[] { true, false })
        {
            await using var restarted = new ApiFactory(sessionKey: sameKey ? key : null, sqlite: sqlite);
            using var client = restarted.CreateClient();
            client.DefaultRequestHeaders.Add("Cookie", cookie);
            var response = await client.GetAsync("/api/auth/me");
            Assert.Equal(OK, response.StatusCode);
            var session = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(sameKey, session.GetProperty("authenticated").GetBoolean());
            if (sameKey) Assert.Equal(id, session.GetProperty("user").GetProperty("id").GetGuid());
            Assert.Equal(sameKey ? OK : Unauthorized, (await client.GetAsync("/api/orders")).StatusCode);
        }
    }

    [Fact]
    public async Task AllDataRoutesRequireAuthentication()
    {
        await using var factory = new ApiFactory();
        using var client = factory.Start();
        var id = Guid.NewGuid();
        foreach (var path in new[] { "/api/customers", "/api/credentials", "/api/orders" })
        {
            Assert.Equal(Unauthorized, (await client.GetAsync(path)).StatusCode);
            Assert.Equal(Unauthorized, (await client.PostAsJsonAsync(path, new { })).StatusCode);
            Assert.Equal(Unauthorized, (await client.PutAsJsonAsync($"{path}/{id}", new { })).StatusCode);
            Assert.Equal(Unauthorized, (await client.DeleteAsync($"{path}/{id}")).StatusCode);
        }
        foreach (var path in new[] { $"/api/customers/{id}", $"/api/credentials/{id}/password", "/api/dashboard/summary" })
            Assert.Equal(Unauthorized, (await client.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task FiveFailuresLockForTenSecondsWithoutExtendingOnRetries()
    {
        await using var factory = new ApiFactory();
        using var client = factory.Start();
        var wrong = await SignIn(client, "invalid");
        var unknown = await SignIn(client, "invalid", "other@example.invalid");
        Assert.Equal(Unauthorized, wrong.StatusCode);
        Assert.Equal(Unauthorized, unknown.StatusCode);
        Assert.Equal(await wrong.Content.ReadAsStringAsync(), await unknown.Content.ReadAsStringAsync());
        for (int i = 0; i < 2; i++)
            Assert.Equal(Unauthorized, (await SignIn(client, "invalid")).StatusCode);
        static async Task CheckCountdown(HttpResponseMessage response, int seconds)
        {
            Assert.Equal(TooManyRequests, response.StatusCode);
            Assert.Equal(TimeSpan.FromSeconds(seconds), response.Headers.RetryAfter!.Delta);
            var body = await response.Content.ReadFromJsonAsync<JsonElement>();
            Assert.Equal(seconds, body.GetProperty("retryAfterSeconds").GetInt32());
            Assert.Equal($"Nhập sai nhiều lần, thử lại sau {seconds} giây.", body.GetProperty("message").GetString());
        }
        await CheckCountdown(await SignIn(client, "invalid"), 10);
        for (int i = 0; i < 10; i++)
        {
            factory.Clock.Offset = TimeSpan.FromSeconds(i + 0.25);
            await CheckCountdown(await SignIn(client, factory.Password), 10 - i);
        }
        factory.Clock.Offset = TimeSpan.FromSeconds(10);
        Assert.Equal(OK, (await SignIn(client, factory.Password)).StatusCode);
    }

    [Fact]
    public async Task SuccessfulLoginClearsFailures()
    {
        await using var factory = new ApiFactory();
        using var client = factory.Start();
        for (int i = 0; i < 4; i++)
            Assert.Equal(Unauthorized, (await SignIn(client, "invalid")).StatusCode);
        Assert.Equal(OK, (await SignIn(client, factory.Password)).StatusCode);
        for (int i = 0; i < 4; i++)
            Assert.Equal(Unauthorized, (await SignIn(client, "invalid")).StatusCode);
        Assert.Equal(OK, (await SignIn(client, factory.Password)).StatusCode);
    }

    [Fact]
    public async Task LoginLimitDoesNotThrottleData()
    {
        await using var factory = new ApiFactory();
        using var client = factory.Start();
        Assert.Equal(OK, (await SignIn(client, factory.Password)).StatusCode);
        for (int i = 0; i < 9; i++)
            Assert.Equal(BadRequest, (await SignIn(client, "")).StatusCode);
        var limited = await SignIn(client, factory.Password);
        Assert.Equal(TooManyRequests, limited.StatusCode);
        Assert.NotNull(limited.Headers.RetryAfter);
        for (int i = 0; i < 12; i++)
            Assert.Equal(OK, (await client.GetAsync("/api/orders")).StatusCode);
        Assert.Equal(OK, (await client.GetAsync("/api/dashboard/summary")).StatusCode);
    }

    [Fact]
    public async Task CredentialsStayOutOfListsAndLogs()
    {
        await using var factory = new ApiFactory();
        using var client = factory.Start();
        string marker = Guid.NewGuid().ToString("N");
        client.DefaultRequestHeaders.Authorization = new("Bearer", marker);
        Assert.Equal(Unauthorized, (await SignIn(client, marker)).StatusCode);
        var signed = await SignIn(client, factory.Password);
        Assert.Equal(OK, signed.StatusCode);
        var token = signed.Headers.GetValues("Set-Cookie").Single().Split(';')[0].Split('=', 2)[1];
        var customer = await client.PostAsJsonAsync("/api/customers", new { name = "QA" });
        var customerId = (await customer.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var password = Guid.NewGuid().ToString("N");
        var account = await client.PostAsJsonAsync("/api/credentials", new { customerId, username = "QA", password });
        Assert.Equal(Created, account.StatusCode);
        var id = (await account.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        foreach (var path in new[] { "/api/credentials", $"/api/customers/{customerId}" })
        {
            var text = await client.GetStringAsync(path);
            Assert.False(text.Contains("password", StringComparison.OrdinalIgnoreCase) || text.Contains(password));
        }
        var reveal = await client.GetAsync($"/api/credentials/{id}/password");
        Assert.True(reveal.Headers.CacheControl!.NoStore);
        Assert.True((await reveal.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("password").GetString() == password);
        var invalid = await client.PostAsJsonAsync("/api/orders?token=" + marker, new { price = password });
        Assert.Equal(BadRequest, invalid.StatusCode);
        // Never include captured messages in test diagnostics, even on failure.
        var capturedFailure = factory.Logs.Messages.Any(m => m.Contains("401"));
        Assert.True(capturedFailure);
        var secrets = new[] { password, marker, token, factory.Password, factory.Key, factory.Connection, factory.Connection.Split('=').Last() };
        var leaked = factory.Logs.Messages.Any(message => secrets.Any(message.Contains));
        Assert.False(leaked);
    }

    [Fact]
    public async Task RejectsOversizedAndInvalidInputBeforeSaving()
    {
        await using var factory = new ApiFactory();
        using var client = factory.Start();
        Assert.Equal(BadRequest, (await SignIn(client, new string('x', 1025))).StatusCode);
        Assert.Equal(OK, (await SignIn(client, factory.Password)).StatusCode);
        foreach (var name in new[] { " ", "a\0b", new string('x', 161) })
            Assert.Equal(BadRequest, (await client.PostAsJsonAsync("/api/customers", new { name })).StatusCode);
        var huge = new { name = "QA", note = new string('x', 65536) };
        Assert.Equal(413, (int)(await client.PostAsync("/api/customers",
            new StringContent(JsonSerializer.Serialize(huge), System.Text.Encoding.UTF8, "application/json"))).StatusCode);
        var customerId = Guid.NewGuid();
        var credential = new { customerId, username = new string('x', 255), password = "QA" };
        Assert.Equal(BadRequest, (await client.PostAsJsonAsync("/api/credentials", credential)).StatusCode);
        var order = new { customerId, courseName = new string('x', 251), price = 5, status = "xong", paymentStatus = "chua-thu" };
        Assert.Equal(BadRequest, (await client.PostAsJsonAsync("/api/orders", order)).StatusCode);
        Assert.Empty(await client.GetFromJsonAsync<JsonElement[]>("/api/customers") ?? throw new InvalidOperationException());
    }
}
