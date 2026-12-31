using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;

namespace Api.Security;

// TicketDataFormat supplies the framework's ticket serialization and purpose chain.
public sealed class SessionProtector : IDataProtector
{
    const int NonceSize = 12, TagSize = 16;
    readonly byte[] key;

    public SessionProtector(string encoded)
    {
        key = new byte[32];
        if (!Convert.TryFromBase64String(encoded, key, out var count) || count != key.Length)
            throw new InvalidOperationException("DATA_PROTECTION_KEY phải là Base64 của 32 byte.");
    }

    SessionProtector(byte[] derived) => key = derived;

    public IDataProtector CreateProtector(string purpose) =>
        new SessionProtector(HKDF.DeriveKey(HashAlgorithmName.SHA256, key, 32, info: Encoding.UTF8.GetBytes(purpose)));

    public byte[] Protect(byte[] plaintext)
    {
        var output = new byte[NonceSize + TagSize + plaintext.Length];
        var nonce = output.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);
        using var cipher = new AesGcm(key, TagSize);
        cipher.Encrypt(nonce, plaintext, output.AsSpan(NonceSize + TagSize), output.AsSpan(NonceSize, TagSize));
        return output;
    }

    public byte[] Unprotect(byte[] protectedData)
    {
        if (protectedData.Length < NonceSize + TagSize) throw new CryptographicException();
        var plaintext = new byte[protectedData.Length - NonceSize - TagSize];
        using var cipher = new AesGcm(key, TagSize);
        cipher.Decrypt(protectedData.AsSpan(0, NonceSize), protectedData.AsSpan(NonceSize + TagSize),
            protectedData.AsSpan(NonceSize, TagSize), plaintext);
        return plaintext;
    }
}
