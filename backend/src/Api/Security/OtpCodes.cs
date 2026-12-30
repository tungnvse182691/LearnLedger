using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Api.Security;

public sealed class OtpCodes(string base64Key)
{
    // Derive a separate MAC key. A database dump alone cannot verify guesses.
    readonly byte[] key = HKDF.DeriveKey(HashAlgorithmName.SHA256, Convert.FromBase64String(base64Key),
        32, info: "LearnLedger/email-otp/v1"u8.ToArray());

    byte[] Digest(User user, string otp, DateTime expires) =>
        HMACSHA256.HashData(key, Encoding.ASCII.GetBytes(FormattableString.Invariant(
            $"{user.Id:N}:{user.EmailVerified}:{new DateTimeOffset(expires, TimeSpan.Zero).ToUnixTimeSeconds()}:{otp}")));

    public static bool CanSend(User user, DateTime now) =>
        !(user.OtpLockedUntil > now || user.OtpLastSent > now.AddSeconds(-60) || user.OtpFourthSent > now.AddMinutes(-15));

    public AccountMail Issue(User user, DateTime now)
    {
        var reset = user.EmailVerified;
        var previous = reset ? user.ResetHash : user.VerificationHash;
        var oldExpiry = reset ? user.ResetExpiresAt : user.VerificationExpiresAt;
        string code;
        do { code = RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture); }
        while (oldExpiry.HasValue && previous == Convert.ToHexString(Digest(user, code, oldExpiry.Value)));
        var expires = now.AddMinutes(10);
        var hash = Convert.ToHexString(Digest(user, code, expires));
        if (reset) { user.ResetHash = hash; user.ResetExpiresAt = expires; }
        else { user.VerificationHash = hash; user.VerificationExpiresAt = expires; }
        user.OtpFourthSent = user.OtpThirdSent;
        user.OtpThirdSent = user.OtpPreviousSent;
        user.OtpPreviousSent = user.OtpLastSent;
        user.OtpLastSent = now;
        user.OtpVersion = Guid.NewGuid();
        return new AccountMail(user.Email, reset ? "Đặt lại mật khẩu" : "Xác thực email", code, user.DisplayName, reset);
    }

    static IResult Invalid() => Results.BadRequest(new { message = "Mã OTP không hợp lệ hoặc đã hết hạn." });
    static IResult Locked(HttpContext ctx, TimeSpan wait)
    {
        var retryAfterSeconds = (int)Math.Ceiling(wait.TotalSeconds);
        ctx.Response.Headers.RetryAfter = retryAfterSeconds.ToString(CultureInfo.InvariantCulture);
        return Results.Json(new { message = $"Nhập sai OTP nhiều lần, thử lại sau {retryAfterSeconds} giây.", retryAfterSeconds }, statusCode: 429);
    }

    public async Task<IResult> Redeem(LedgerDb db, string? email, string? otp, TimeProvider clock, HttpContext ctx, Action<User>? reset)
    {
        if (email == null || otp is not { Length: 6 } || !otp.All(char.IsAsciiDigit)) return Invalid();
        var recovery = reset != null;
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email && u.EmailVerified == recovery);
        if (user == null) return Invalid();
        var now = clock.GetUtcNow().UtcDateTime;
        if (user.OtpLockedUntil > now) return Locked(ctx, user.OtpLockedUntil.Value - now);
        var hash = recovery ? user.ResetHash : user.VerificationHash;
        var expires = recovery ? user.ResetExpiresAt : user.VerificationExpiresAt;
        if (hash == null || !expires.HasValue || expires <= now) return Invalid();
        var valid = CryptographicOperations.FixedTimeEquals(Convert.FromHexString(hash), Digest(user, otp, expires.Value));
        user.OtpVersion = Guid.NewGuid();
        if (valid)
        {
            reset?.Invoke(user);
            user.EmailVerified = true;
            user.ResetHash = user.VerificationHash = null;
            user.ResetExpiresAt = user.VerificationExpiresAt = null;
            user.OtpFailures = 0;
            user.OtpLockedUntil = null;
            if (!recovery) user.OtpLastSent = user.OtpPreviousSent = user.OtpThirdSent = user.OtpFourthSent = null;
        }
        else if (++user.OtpFailures >= 5)
        {
            user.OtpFailures = 0;
            user.OtpLockedUntil = now.AddMinutes(5);
        }

        // OtpVersion is a concurrency token: only one competing operation can commit.
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateConcurrencyException) { return Invalid(); }
        if (user.OtpLockedUntil > now) return Locked(ctx, user.OtpLockedUntil.Value - now);
        return valid ? Results.NoContent() : Invalid();
    }
}
