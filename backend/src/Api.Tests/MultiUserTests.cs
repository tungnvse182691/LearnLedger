using System.Net.Http.Json;
using System.Text.Json;
using Api.Data;
using Api.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using static System.Net.HttpStatusCode;

namespace Api.Tests;

public class MultiUserTests
{
    const string Auth = "/api/auth/";
    static bool Live => Environment.GetEnvironmentVariable("LEARNLEDGER_LIVE_TEST") == "1";
    static Task<HttpResponseMessage> Register(HttpClient c, string email, string password) =>
        c.PostAsJsonAsync(Auth + "register", new { email, password, displayName = "Người thử" });
    static Task<HttpResponseMessage> Verify(HttpClient c, string email, string otp) =>
        c.PostAsJsonAsync(Auth + "verify-email", new { email, otp });
    static Task<HttpResponseMessage> Login(HttpClient c, string email, string password) =>
        c.PostAsJsonAsync(Auth + "login", new { email, password });

    [Fact]
    public async Task UserFlowsRegistrationRecoveryAndExpiry()
    {
        await using var f = new ApiFactory(live: Live);
        using var c = f.Start();
        var email = ApiFactory.NewEmail();
        var password = Guid.NewGuid().ToString();
        var first = await Register(c, email, password);
        Assert.Equal(Accepted, first.StatusCode);
        var duplicate = await Register(c, email.ToUpperInvariant(), Guid.NewGuid().ToString());
        Assert.Equal(Accepted, duplicate.StatusCode);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await duplicate.Content.ReadAsStringAsync());
        var count = f.Inbox.Messages.Count;
        Assert.Equal(1, count);
        Assert.Equal(Unauthorized, (await Login(c, email, password)).StatusCode);
        var old = f.Inbox.Code(email);
        Assert.True(old.Length == 6 && old.All(char.IsAsciiDigit));
        f.Clock.Offset = TimeSpan.FromSeconds(59);
        Assert.Equal(Accepted, (await c.PostAsJsonAsync(Auth + "resend-verification", new { email })).StatusCode);
        Assert.True(f.Inbox.Code(email) == old);
        f.Clock.Offset = TimeSpan.FromSeconds(60);
        Assert.Equal(Accepted, (await c.PostAsJsonAsync(Auth + "resend-verification", new { email })).StatusCode);
        Assert.Equal(BadRequest, (await Verify(c, email, old)).StatusCode);
        var expired = f.Inbox.Code(email);
        f.Clock.Offset += TimeSpan.FromMinutes(10);
        Assert.Equal(BadRequest, (await Verify(c, email, expired)).StatusCode);
        Assert.Equal(Accepted, (await c.PostAsJsonAsync(Auth + "resend-verification", new { email })).StatusCode);
        var verificationCode = f.Inbox.Code(email);
        Assert.Equal(NoContent, (await Verify(c, email, verificationCode)).StatusCode);
        Assert.Equal(BadRequest, (await Verify(c, email, verificationCode)).StatusCode);
        Assert.Equal(OK, (await Login(c, email, password)).StatusCode);
        var me = await c.GetFromJsonAsync<JsonElement>(Auth + "me");
        Assert.Equal(email, me.GetProperty("user").GetProperty("email").GetString());
        var newPassword = Guid.NewGuid().ToString();
        Task<HttpResponseMessage> Reset(string otp) => c.PostAsJsonAsync(Auth + "reset-password", new { email, otp, newPassword });
        var unknown = await c.PostAsJsonAsync(Auth + "forgot-password", new { email = ApiFactory.NewEmail() });
        var forgot = await c.PostAsJsonAsync(Auth + "forgot-password", new { email });
        Assert.Equal(Accepted, forgot.StatusCode);
        Assert.Equal(await unknown.Content.ReadAsStringAsync(), await forgot.Content.ReadAsStringAsync());
        var current = f.Inbox.Code(email);
        var wrong = current == "000000" ? "000001" : "000000";
        Assert.Equal(BadRequest, (await Reset(wrong)).StatusCode);
        Assert.Equal(Accepted, (await c.PostAsJsonAsync(Auth + "forgot-password", new { email })).StatusCode);
        Assert.True(current == f.Inbox.Code(email));
        f.Clock.Offset += TimeSpan.FromMinutes(10);
        Assert.Equal(BadRequest, (await Reset(f.Inbox.Code(email))).StatusCode);
        Assert.Equal(Accepted, (await c.PostAsJsonAsync(Auth + "forgot-password", new { email })).StatusCode);
        var reset = f.Inbox.Code(email);
        using (var scope = f.Services.CreateScope())
        {
            var user = await scope.ServiceProvider.GetRequiredService<LedgerDb>().Users.SingleAsync(u => u.Email == email);
            Assert.True(user.ResetHash?.Length == 64 && user.ResetHash != reset && user.PasswordHash != password && user.VerificationHash == null);
        }
        Assert.Equal(NoContent, (await Reset(reset)).StatusCode);
        Assert.Equal(BadRequest, (await Reset(reset)).StatusCode);
        Assert.Equal(Unauthorized, (await c.GetAsync("/api/orders")).StatusCode);
        Assert.Equal(Unauthorized, (await Login(c, email, password)).StatusCode);
        Assert.Equal(OK, (await Login(c, email, newPassword)).StatusCode);
        var secrets = new[] { password, newPassword, reset, verificationCode, expired, old };
        var leaked = f.Logs.Messages.Any(m => secrets.Any(m.Contains));
        Assert.False(leaked);
    }

    [Fact]
    public async Task UserFlowsIsolateBothLedgers()
    {
        await using var f = new ApiFactory(live: Live);
        using var a = f.Start();
        using var b = f.CreateClient();
        const string customers = "/api/customers", accounts = "/api/credentials", orders = "/api/orders";
        async Task<Guid> Add(HttpClient client, string url, object data)
        {
            var response = await client.PostAsJsonAsync(url, data);
            Assert.Equal(Created, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        }
        var today = Api.Features.Dashboard.Today(f.Clock);
        var pw = Guid.NewGuid().ToString();
        var rows = new List<(HttpClient client, Guid customer, Guid account, Guid order, int price)>();
        foreach (var (client, price) in new[] { (a, 500000), (b, 170000) })
        {
            var email = ApiFactory.NewEmail();
            Assert.Equal(Accepted, (await Register(client, email, pw)).StatusCode);
            Assert.Equal(NoContent, (await Verify(client, email, f.Inbox.Code(email))).StatusCode);
            Assert.Equal(OK, (await Login(client, email, pw)).StatusCode);
            var customerId = await Add(client, customers, new { name = "QA", ownerId = Guid.NewGuid() });
            var credentialId = await Add(client, accounts, new { customerId, username = "QA", password = pw });
            var order = await Add(client, orders, new { customerId, credentialId, price, courseName = "QA", status = "xong", paymentStatus = "chua-thu", receivedDate = today, deadline = today });
            rows.Add((client, customerId, credentialId, order, price));
        }
        foreach (var own in rows)
        {
            var other = rows.Single(x => x.client != own.client);
            var c = own.client;
            Assert.Equal(NotFound, (await c.GetAsync($"{customers}/{other.customer}")).StatusCode);
            Assert.Equal(NotFound, (await c.GetAsync($"{accounts}/{other.account}/password")).StatusCode);
            var account = new { customerId = own.customer, username = "changed", password = pw };
            var order = new { customerId = own.customer, credentialId = own.account, price = 1, courseName = "QA", status = "xong", paymentStatus = "chua-thu", receivedDate = today, deadline = today };
            foreach (var (url, id, foreign, body) in new (string, Guid, Guid, object)[] {
                (customers, own.customer, other.customer, new { name = "edited" }),
                (accounts, own.account, other.account, account), (orders, own.order, other.order, order) })
            {
                var list = await c.GetFromJsonAsync<JsonElement[]>(url);
                Assert.Equal(id, Assert.Single(list!).GetProperty("id").GetGuid());
                Assert.Equal(NotFound, (await c.PutAsJsonAsync($"{url}/{foreign}", body)).StatusCode);
                Assert.Equal(NotFound, (await c.DeleteAsync($"{url}/{foreign}")).StatusCode);
            }
            Assert.Equal(NotFound, (await c.PostAsJsonAsync(accounts, account with { customerId = other.customer })).StatusCode);
            Assert.Equal(NotFound, (await c.PostAsJsonAsync(orders, order with { credentialId = other.account })).StatusCode);
            Assert.Equal(NotFound, (await c.PutAsJsonAsync($"{orders}/{own.order}", order with { customerId = other.customer })).StatusCode);
            var summary = await c.GetFromJsonAsync<JsonElement>("/api/dashboard/summary");
            Assert.Equal(own.price, summary.GetProperty("due").GetInt64());
            Assert.Equal(own.price, summary.GetProperty("allProfit").GetInt64());
            Assert.Equal(own.price, summary.GetProperty("current").GetProperty("revenue").GetInt64());
        }
    }

    [Theory]
    [InlineData("register")]
    [InlineData("forgot-password")]
    [InlineData("resend-verification")]
    public async Task LimitsEmailRequests(string path)
    {
        await using var f = new ApiFactory();
        using var c = f.Start();
        for (int i = 0; i < 6; i++)
        {
            var response = await c.PostAsJsonAsync(Auth + path, new { email = f.Email, displayName = "QA", password = f.Password });
            Assert.Equal(i == 5 ? TooManyRequests : Accepted, response.StatusCode);
        }
    }

    [Fact]
    public async Task UserFlowsActivateFromDeliveredMimeMessage()
    {
        var pickup = Directory.CreateTempSubdirectory("LearnLedger-");
        try
        {
            await using var f = new ApiFactory(live: Live, pickup: pickup.FullName);
            using var c = f.Start();
            var email = ApiFactory.NewEmail();
            Assert.Equal(Accepted, (await Register(c, email, f.Password)).StatusCode);
            using var message = await MimeKit.MimeMessage.LoadAsync(pickup.GetFiles("*.eml").Single().FullName);
            Assert.True(message.To.Mailboxes.Single().Address == email);
            var code = System.Text.RegularExpressions.Regex.Match(message.TextBody!, @"\b[0-9]{6}\b").Value;
            Assert.True(code.Length == 6 && message.HtmlBody!.Contains(code));
            Assert.Equal(NoContent, (await Verify(c, email, code)).StatusCode);
            Assert.Equal(OK, (await Login(c, email, f.Password)).StatusCode);
        }
        finally
        {
            foreach (var file in pickup.GetFiles("*.eml")) file.Delete();
            pickup.Delete();
        }
    }

    [Fact]
    public async Task ProductionRequiresKey()
    {
        await using var f = new ApiFactory(production: true, missingKey: true);
        var error = Assert.Throws<InvalidOperationException>(() => f.Start());
        Assert.Contains("RESEND_API_KEY", error.Message);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ProviderSelectionAndInlineGmailLogo(bool hasResend)
    {
        await using var f = new ApiFactory(production: true, missingKey: !hasResend, gmail: true);
        using var client = f.Start();
        var transport = f.Services.GetRequiredService<IMailTransport>();
        if (hasResend) Assert.IsType<ResendSender>(transport);
        else Assert.IsType<GmailSender>(transport);
        var mail = new AccountMail(ApiFactory.NewEmail(), "Xác thực email", "012345");
        using var message = GmailSender.Compose(mail, "sender@example.invalid");
        Assert.Equal("LearnLedger", message.From.Mailboxes.Single().Name);
        Assert.True(message.HtmlBody!.Contains("cid:" + AccountMail.LogoId) && message.HtmlBody.Contains(mail.Code));
        Assert.True(message.TextBody!.Contains(mail.Code) && message.TextBody.Contains("10 phút"));
        var logo = message.BodyParts.Single(p => p.ContentId == AccountMail.LogoId);
        Assert.Equal("image/png", logo.ContentType.MimeType);
        Assert.False(logo.IsAttachment);
    }

    [Fact]
    public async Task UserFlowsOtpLockAndUnlock()
    {
        await using var f = new ApiFactory(live: Live);
        using var c = f.Start();
        var email = ApiFactory.NewEmail();
        Assert.Equal(Accepted, (await Register(c, email, f.Password)).StatusCode);
        var code = f.Inbox.Code(email);
        var wrong = code == "999999" ? "000000" : "999999";
        for (int i = 0; i < 4; i++)
            Assert.Equal(BadRequest, (await Verify(c, email, wrong)).StatusCode);
        var blocked = await Verify(c, email, wrong);
        Assert.Equal(TooManyRequests, blocked.StatusCode);
        Assert.Equal(TimeSpan.FromMinutes(5), blocked.Headers.RetryAfter!.Delta);
        f.Clock.Offset = TimeSpan.FromSeconds(299);
        Assert.Equal(TooManyRequests, (await Verify(c, email, code)).StatusCode);
        await c.PostAsJsonAsync(Auth + "resend-verification", new { email });
        Assert.True(f.Inbox.Code(email) == code);
        f.Clock.Offset = TimeSpan.FromMinutes(5);
        Assert.Equal(NoContent, (await Verify(c, email, code)).StatusCode);
    }

    [Fact]
    public async Task UserFlowsRollingResendLimit()
    {
        await using var f = new ApiFactory(live: Live);
        using var c = f.Start();
        var email = ApiFactory.NewEmail();
        Assert.Equal(Accepted, (await Register(c, email, f.Password)).StatusCode);
        foreach (var (minute, count) in new[] { (1, 2), (2, 3), (3, 4), (14, 4), (15, 5) })
        {
            f.Clock.Offset = TimeSpan.FromMinutes(minute);
            Assert.Equal(Accepted, (await c.PostAsJsonAsync(Auth + "resend-verification", new { email })).StatusCode);
            var delivered = f.Inbox.Messages.Count;
            Assert.Equal(count, delivered);
        }
    }

    [Theory]
    [InlineData(false, "hoàn tất đăng ký")]
    [InlineData(true, "đặt lại mật khẩu")]
    public void OtpTemplatePersonalizesBothAlternativesSafely(bool recovery, string action)
    {
        var mail = new AccountMail(ApiFactory.NewEmail(), recovery ? "Đặt lại mật khẩu" : "Xác thực email",
            "012345", "Minh <Anh> & An", recovery);
        Assert.Contains("Minh &lt;Anh&gt; &amp; An", mail.Html);
        Assert.Contains("Xin chào Minh <Anh> & An,", mail.Text);
        Assert.Contains("Xin chào,", System.Net.WebUtility.HtmlDecode((mail with { DisplayName = null }).Html));
        Assert.Contains("Xin chào,", (mail with { DisplayName = " " }).Text);
        foreach (var body in new[] { mail.Text, System.Net.WebUtility.HtmlDecode(mail.Html).Replace('\u00a0', ' ') })
        {
            Assert.Contains(action, body);
            Assert.Contains("10 phút", body);
            Assert.Contains("Không chia sẻ", body);
            Assert.Contains("012345", body);
        }
        Assert.DoesNotContain("<script", mail.Html);
        Assert.DoesNotContain("https://", mail.Html);
    }

    [Fact]
    public async Task ResendSendsVietnameseHtmlAndPlainText()
    {
        var probe = new MailProbe();
        var sender = new ResendSender(probe, "LearnLedger <mail@example.invalid>");
        await sender.DeliverAsync(new AccountMail(ApiFactory.NewEmail(), "Xác thực email", "012345"), default);
        Assert.True(probe.Valid);
    }

    sealed class MailProbe : HttpMessageHandler, IHttpClientFactory
    {
        public bool Valid { get; private set; }
        public HttpClient CreateClient(string name) => new(this);
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = await request.Content!.ReadFromJsonAsync<JsonElement>(cancellationToken);
            Valid = request.Method == HttpMethod.Post && request.RequestUri?.AbsoluteUri == "https://api.resend.com/emails"
                && body.GetProperty("to").GetArrayLength() == 1 && body.GetProperty("from").GetString()!.Contains("LearnLedger")
                && body.GetProperty("subject").GetString()!.Contains("Xác thực")
                && body.GetProperty("html").GetString()!.Contains("cid:" + AccountMail.LogoId)
                && body.GetProperty("attachments")[0].GetProperty("content_id").GetString() == AccountMail.LogoId
                && body.GetProperty("attachments")[0].GetProperty("content").GetBytesFromBase64().Length > 100
                && body.GetProperty("text").GetString()!.Contains("10 phút");
            return new HttpResponseMessage(OK);
        }
    }
}
