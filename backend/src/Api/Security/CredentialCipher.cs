using System.Security.Cryptography;
using System.Text;

namespace Api.Security;

public sealed class CredentialCipher
{
    readonly byte[] key;
    const int NonceSize = 12, TagSize = 16, Header = NonceSize + TagSize;

    public CredentialCipher(string base64)
    {
        key = Convert.FromBase64String(base64);
        if (key.Length != 32) throw new InvalidOperationException("CREDENTIAL_KEY phải có 32 byte.");
    }

    // Bind each envelope to its record so ciphertext cannot be swapped between accounts.
    public byte[] Encrypt(Guid id, string password)
    {
        var plain = Encoding.UTF8.GetBytes(password);
        try
        {
            var envelope = new byte[Header + plain.Length];
            var nonce = envelope.AsSpan(0, NonceSize);
            RandomNumberGenerator.Fill(nonce);
            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(nonce, plain, envelope.AsSpan(Header), envelope.AsSpan(NonceSize, TagSize), id.ToByteArray());
            return envelope;
        }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }

    public string Decrypt(Guid id, byte[] envelope)
    {
        var plain = new byte[envelope.Length - Header];
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(envelope.AsSpan(0, NonceSize), envelope.AsSpan(Header),
                envelope.AsSpan(NonceSize, TagSize), plain, id.ToByteArray());
            return Encoding.UTF8.GetString(plain);
        }
        finally { CryptographicOperations.ZeroMemory(plain); }
    }
}
