using System.Net.Http.Headers;
using System.Text.Encodings.Web;
using System.Threading.Channels;

namespace Api.Security;

public record AccountMail(string To, string Subject, string Link, string Lifetime)
{
    public string Text => $"LearnLedger — {Subject}\n{Link}\nLiên kết dùng một lần, có hiệu lực trong {Lifetime}. Nếu bạn không yêu cầu, hãy bỏ qua email này.";
    public string Html => $"""
        <div lang="vi" style="font:16px Arial;color:#18342f">
        <strong style="color:#087761">LearnLedger</strong>
        <h2>{Subject}</h2>
        <p><a style="color:#087761" href="{HtmlEncoder.Default.Encode(Link)}">{Subject}</a></p>
        <p>Liên kết dùng một lần, có hiệu lực trong {Lifetime}.</p>
        <p>Nếu bạn không yêu cầu, hãy bỏ qua email này.</p></div>
        """;

    public static void Configure(WebApplicationBuilder builder, string[] origins)
    {
        var dev = builder.Environment.IsDevelopment();
        var frontend = builder.Configuration["FRONTEND_URL"] ?? (dev ? "http://localhost:5173" : "https://learnledger-theta.vercel.app");
        if (!origins.Contains(frontend)) throw new InvalidOperationException("FRONTEND_URL phải nằm trong CORS_ORIGINS.");
        builder.Services.AddSingleton(new LinkOrigin(frontend));
        var key = builder.Configuration["RESEND_API_KEY"];
        if (string.IsNullOrWhiteSpace(key))
        {
            if (!dev) throw new InvalidOperationException("Thiếu RESEND_API_KEY để gửi email LearnLedger.");
            builder.Services.AddSingleton<IMailSender, LocalMail>();
            return;
        }
        var from = builder.Configuration["RESEND_FROM"];
        if (!System.Net.Mail.MailAddress.TryCreate(from, out _)) throw new InvalidOperationException("Cần RESEND_FROM hợp lệ.");
        builder.Services.AddHttpClient("resend", client =>
        {
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
            client.Timeout = TimeSpan.FromSeconds(10);
        }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        builder.Services.AddSingleton(sp => new ResendSender(sp.GetRequiredService<IHttpClientFactory>(), from!));
        builder.Services.AddSingleton<MailQueue>();
        builder.Services.AddSingleton<IMailSender>(sp => sp.GetRequiredService<MailQueue>());
        builder.Services.AddHostedService(sp => sp.GetRequiredService<MailQueue>());
    }
}

public record LinkOrigin(string Url);
public interface IMailSender { void Send(AccountMail mail); }

sealed class LocalMail(ILoggerFactory logs) : IMailSender
{
    public void Send(AccountMail mail) =>
        logs.CreateLogger("LearnLedger.LocalMail").LogInformation("LearnLedger DEV {Link}", mail.Link);
}

public sealed class ResendSender(IHttpClientFactory clients, string from)
{
    public async Task DeliverAsync(AccountMail mail, CancellationToken ct)
    {
        using var client = clients.CreateClient("resend");
        using var response = await client.PostAsJsonAsync("https://api.resend.com/emails",
            new { from, to = new[] { mail.To }, mail.Subject, mail.Html, mail.Text }, ct);
        response.EnsureSuccessStatusCode();
    }
}

// Provider latency and delivery errors must not reveal account membership.
sealed class MailQueue(ResendSender sender, ILoggerFactory logs) : BackgroundService, IMailSender
{
    readonly Channel<AccountMail> queue = Channel.CreateBounded<AccountMail>(256);
    readonly ILogger log = logs.CreateLogger("LearnLedger.Mail");
    public void Send(AccountMail mail)
    {
        if (!queue.Writer.TryWrite(mail)) log.LogError("Hàng đợi email LearnLedger đã đầy.");
    }
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var mail in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try { await sender.DeliverAsync(mail, stoppingToken); }
            catch (Exception) when (!stoppingToken.IsCancellationRequested)
            {
                log.LogError("Gửi email LearnLedger thất bại. Kiểm tra kết nối và cấu hình Resend.");
            }
        }
    }
}
