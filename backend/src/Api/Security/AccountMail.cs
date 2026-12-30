using MailKit;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Threading.Channels;
using MailKit.Security;
using MimeKit;

namespace Api.Security;

public partial record AccountMail(string To, string Subject, string Code, string? DisplayName = null, bool Recovery = false)
{
    public const string LogoId = "logo@learnledger";
    public static readonly byte[] Logo = ReadLogo();

    static byte[] ReadLogo()
    {
        using var resource = typeof(AccountMail).Assembly.GetManifestResourceStream("learnledger.png")!;
        using var buffer = new MemoryStream();
        resource.CopyTo(buffer);
        return buffer.ToArray();
    }

    public override string ToString() => "LearnLedger OTP";
    public static void Configure(WebApplicationBuilder builder)
    {
        var config = builder.Configuration;
        var key = config["RESEND_API_KEY"];
        var account = config["GMAIL_USERNAME"];
        var password = config["GMAIL_APP_PASSWORD"];
        if (!string.IsNullOrWhiteSpace(key))
        {
            if (!MailAddress.TryCreate(config["RESEND_FROM"], out var from))
                throw new InvalidOperationException("Cần RESEND_FROM hợp lệ.");
            builder.Services.AddHttpClient("resend", client =>
            {
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", key);
                client.Timeout = TimeSpan.FromSeconds(10);
            }).ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
            builder.Services.AddSingleton<IMailTransport>(sp =>
                new ResendSender(sp.GetRequiredService<IHttpClientFactory>(), $"LearnLedger <{from.Address}>"));
        }
        else if (MailAddress.TryCreate(account, out var gmail) && gmail.Address == account && !string.IsNullOrWhiteSpace(password))
            builder.Services.AddSingleton<IMailTransport>(new GmailSender(account, password));
        else if (builder.Environment.IsDevelopment() && string.IsNullOrWhiteSpace(account) && string.IsNullOrWhiteSpace(password))
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "LearnLedger", "DevMail");
            builder.Services.AddSingleton<IMailSender>(new LocalMail(folder));
            return;
        }
        else throw new InvalidOperationException("Cần RESEND_API_KEY và RESEND_FROM hoặc GMAIL_USERNAME và GMAIL_APP_PASSWORD.");
        builder.Services.AddSingleton<MailQueue>();
        builder.Services.AddSingleton<IMailSender>(sp => sp.GetRequiredService<MailQueue>());
        builder.Services.AddHostedService(sp => sp.GetRequiredService<MailQueue>());
    }
}

public interface IMailSender { void Send(AccountMail mail); }
public interface IMailTransport { Task DeliverAsync(AccountMail mail, CancellationToken ct); }

public sealed class LocalMail(string folder) : IMailSender
{
    public void Send(AccountMail mail)
    {
        Directory.CreateDirectory(folder);
        using var message = GmailSender.Compose(mail, "dev@example.invalid");
        message.WriteTo(Path.Combine(folder, $"{Guid.NewGuid():N}.eml"));
    }
}

public sealed class GmailSender(string account, string password) : IMailTransport
{
    public static MimeMessage Compose(AccountMail mail, string from)
    {
        var message = new MimeMessage { Subject = mail.Subject + " | LearnLedger" };
        message.From.Add(new MailboxAddress("LearnLedger", from));
        message.To.Add(new MailboxAddress("", mail.To));
        var body = new BodyBuilder { TextBody = mail.Text, HtmlBody = mail.Html };
        var image = body.LinkedResources.Add("learnledger.png", AccountMail.Logo, new ContentType("image", "png"));
        image.ContentId = AccountMail.LogoId;
        image.ContentDisposition = new ContentDisposition(ContentDisposition.Inline);
        message.Body = body.ToMessageBody();
        return message;
    }

    public async Task DeliverAsync(AccountMail mail, CancellationToken ct)
    {
        using var message = Compose(mail, account);
        using var smtp = new MailKit.Net.Smtp.SmtpClient { Timeout = 15000 };
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        await smtp.ConnectAsync("smtp.gmail.com", 587, SecureSocketOptions.StartTls, timeout.Token);
        await smtp.AuthenticateAsync(account, password, timeout.Token);
        await smtp.SendAsync(message, timeout.Token);
        await smtp.DisconnectAsync(true, timeout.Token);
    }
}

public sealed class ResendSender(IHttpClientFactory clients, string from) : IMailTransport
{
    public async Task DeliverAsync(AccountMail mail, CancellationToken ct)
    {
        using var client = clients.CreateClient("resend");
        using var response = await client.PostAsJsonAsync("https://api.resend.com/emails", new
        {
            from,
            to = new[] { mail.To },
            subject = mail.Subject + " | LearnLedger",
            mail.Html,
            mail.Text,
            attachments = new[] { new { filename = "learnledger.png", content = Convert.ToBase64String(AccountMail.Logo),
                content_id = AccountMail.LogoId, content_type = "image/png" } }
        }, ct);
        response.EnsureSuccessStatusCode();
    }
}

// Provider latency and delivery errors must not reveal account membership.
sealed class MailQueue(IMailTransport sender, ILoggerFactory logs) : BackgroundService, IMailSender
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
                log.LogError("Gửi email LearnLedger thất bại. Kiểm tra kết nối và cấu hình email.");
            }
        }
    }
}
