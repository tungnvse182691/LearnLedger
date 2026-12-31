using System.Net;

namespace Api.Security;

public partial record AccountMail
{
    string Greeting => string.IsNullOrWhiteSpace(DisplayName)
        ? "Xin chào,"
        : $"Xin chào {string.Join(" ", DisplayName.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))},";

    const string Prompt = "Nhập mã dưới đây để ";
    string ActionText => Recovery ? "đặt lại mật khẩu LearnLedger." : "hoàn tất đăng ký LearnLedger.";
    string HtmlInstruction => Prompt + ActionText.Replace(" ", "&nbsp;");

    const string Warning = "Không chia sẻ mã này với bất kỳ ai.";
    const string Ignore = "Nếu bạn không yêu cầu mã này, hãy bỏ qua email này.";

    public string Text => $"""
        LearnLedger | {Subject}

        {Greeting}
        {Prompt}{ActionText}

        Mã OTP: {Code}
        Mã chỉ dùng một lần và có hiệu lực trong 10 phút.
        {Warning}

        LearnLedger
        {Ignore}
        """;

    public string Html => $"""
        <!doctype html>
        <html lang="vi" xmlns="http://www.w3.org/1999/xhtml">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width,initial-scale=1">
          <meta name="color-scheme" content="light">
          <meta name="supported-color-schemes" content="light">
          <title>{WebUtility.HtmlEncode(Subject)} | LearnLedger</title>
        </head>
        <body bgcolor="#F7F3EC" style="margin:0;padding:0;background-color:#F7F3EC;color:#1A1E26;font-family:Arial,Helvetica,sans-serif;-webkit-text-size-adjust:100%;">
          <div style="display:none;max-height:0;overflow:hidden;mso-hide:all;">{WebUtility.HtmlEncode(Subject)} trên LearnLedger. Mã của bạn có hiệu lực trong 10 phút.</div>
          <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" bgcolor="#F7F3EC" style="background-color:#F7F3EC;border-collapse:collapse;">
            <tr><td align="center" style="padding:32px 16px 28px;">
              <!--[if mso]><table role="presentation" align="center" width="536" cellpadding="0" cellspacing="0" border="0"><tr><td><![endif]-->
              <table role="presentation" width="100%" align="center" cellpadding="0" cellspacing="0" border="0" style="max-width:536px;table-layout:fixed;">
                <tr><td align="center" style="padding:0 0 24px;">
                  <table role="presentation" align="center" cellspacing="0" cellpadding="0" border="0">
                    <tr>
                      <td width="54" height="54" align="center" valign="middle" bgcolor="#1A1E26" style="width:54px;height:54px;border-radius:11px;background-color:#1A1E26;font-size:0;line-height:0;">
                        <table role="presentation" width="30" cellspacing="0" cellpadding="0" border="0" style="width:30px;border-collapse:separate;">
                          <tr><td style="border-left:6px solid #FFFFFF;border-bottom:6px solid #FFFFFF;border-radius:2px;padding:8px 0 4px 4px;">
                            <table role="presentation" width="20" cellspacing="0" cellpadding="0" border="0">
                              <tr><td height="4" bgcolor="#F0A840" style="height:4px;line-height:4px;font-size:1px;border-radius:2px;">&nbsp;</td></tr>
                              <tr><td height="5" style="height:5px;line-height:5px;font-size:1px;">&nbsp;</td></tr>
                              <tr><td height="4" bgcolor="#F0A840" style="height:4px;line-height:4px;font-size:1px;border-radius:2px;">&nbsp;</td></tr>
                              <tr><td height="5" style="height:5px;line-height:5px;font-size:1px;">&nbsp;</td></tr>
                              <tr><td height="4" bgcolor="#F0A840" style="height:4px;line-height:4px;font-size:1px;border-right:6px solid #1A1E26;border-radius:2px;">&nbsp;</td></tr>
                            </table>
                          </td></tr>
                        </table>
                      </td>
                      <td valign="middle" style="padding-left:12px;white-space:nowrap;font-family:Arial,Helvetica,sans-serif;font-size:29px;line-height:36px;font-weight:bold;letter-spacing:-0.8px;color:#1A1E26;">Learn<span style="color:#A85B08;">Ledger</span></td>
                    </tr>
                  </table>
                </td></tr>
                <tr><td bgcolor="#FFFFFF" align="center" style="background-color:#FFFFFF;border:1px solid #E7DFD2;border-radius:20px;padding:32px 6% 30px;">
                  <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0" style="table-layout:fixed;">
                    <tr><td align="center" style="font-family:Arial,Helvetica,sans-serif;color:#1A1E26;font-size:28px;font-weight:bold;letter-spacing:-0.6px;line-height:36px;">{WebUtility.HtmlEncode(Subject)}</td></tr>
                    <tr><td align="center" style="padding:20px 0 6px;font-family:Arial,Helvetica,sans-serif;color:#1A1E26;font-size:16px;line-height:24px;overflow-wrap:anywhere;word-break:break-word;">{WebUtility.HtmlEncode(Greeting)}</td></tr>
                    <tr><td align="center" style="font-family:Arial,Helvetica,sans-serif;color:#5B6572;font-size:15px;line-height:24px;">{HtmlInstruction}</td></tr>
                    <tr><td style="padding:24px 0 22px;">
                      <table role="presentation" width="100%" cellspacing="0" cellpadding="0" border="0">
                        <tr><td align="center" bgcolor="#FFF5DF" style="background-color:#FFF5DF;border:1px solid #F1D8A7;border-radius:14px;padding:20px 0 18px;">
                          <div style="font-family:Arial,Helvetica,sans-serif;color:#5B6572;font-size:11px;line-height:16px;letter-spacing:2px;font-weight:bold;">MÃ OTP</div>
                          <div dir="ltr" style="padding:6px 0 6px 7px;font-family:'Courier New',Courier,monospace;font-size:46px;line-height:56px;font-weight:bold;color:#994D00;letter-spacing:7px;white-space:nowrap;">{WebUtility.HtmlEncode(Code)}</div>
                          <div style="font-family:Arial,Helvetica,sans-serif;font-size:14px;line-height:22px;color:#5B6572;">Có hiệu lực trong <strong style="color:#1A1E26;">10 phút</strong></div>
                        </td></tr>
                      </table>
                    </td></tr>
                    <tr><td align="center" style="font-family:Arial,Helvetica,sans-serif;font-size:14px;line-height:22px;color:#5B6572;">Mã chỉ dùng một lần.<br><strong style="color:#1A1E26;">{Warning}</strong></td></tr>
                  </table>
                </td></tr>
                <tr><td align="center" style="padding:24px 8px 0;font-family:Arial,Helvetica,sans-serif;font-size:13px;line-height:20px;color:#5B6572;">
                  <strong style="color:#5B6572;">LearnLedger</strong><br>{Ignore}
                </td></tr>
              </table>
              <!--[if mso]></td></tr></table><![endif]-->
            </td></tr>
          </table>
        </body>
        </html>
        """;
}
