using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EvilBrains.EvilStock.Domain.SourceKeys;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.SourceKeys;

/// <summary>
/// AES-256-GCM with a random nonce per encryption. The source, or the given associated data, binds a secret to what it
/// was saved for.
/// </summary>
internal sealed class SourceKeyCipher(IOptions<SourceKeyOptions> options) : ISourceKeyCipher
{
    private const int NonceSize = 12;

    private const int TagSize = 16;

    private static readonly byte[] FingerprintInfo = "fingerprint"u8.ToArray();

    public bool Configured => options.Value.EncryptionKey is not null;

    public byte[] Encrypt(KeySource source, SourceSecret secret)
    {
        var plain = JsonSerializer.SerializeToUtf8Bytes(new StoredSecret(secret.ApiKey, secret.ApiSecret));

        try
        {
            return this.Seal(plain, Associated(source));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    public SourceSecret? Decrypt(KeySource source, byte[] encrypted)
    {
        var plain = this.Open(encrypted, Associated(source));

        if (plain is null)
            return null;

        try
        {
            var stored = JsonSerializer.Deserialize<StoredSecret>(plain);

            return stored is { ApiKey: { } apiKey } ? new SourceSecret { ApiKey = apiKey, ApiSecret = stored.ApiSecret } : null;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    public byte[] EncryptText(string text, string associated)
    {
        var plain = Encoding.UTF8.GetBytes(text);

        try
        {
            return this.Seal(plain, Encoding.UTF8.GetBytes(associated));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    public string? DecryptText(byte[] encrypted, string associated)
    {
        var plain = this.Open(encrypted, Encoding.UTF8.GetBytes(associated));

        if (plain is null)
            return null;

        try
        {
            return Encoding.UTF8.GetString(plain);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    public string Fingerprint(string text)
    {
        var key = this.Key();
        var fingerprintKey = HKDF.DeriveKey(HashAlgorithmName.SHA256, key, HMACSHA256.HashSizeInBytes, info: FingerprintInfo);

        try
        {
            return Convert.ToHexStringLower(HMACSHA256.HashData(fingerprintKey, Encoding.UTF8.GetBytes(text)));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(fingerprintKey);
        }
    }

    private byte[] Seal(byte[] plain, byte[] associated)
    {
        var encrypted = new byte[NonceSize + TagSize + plain.Length];
        var nonce = encrypted.AsSpan(0, NonceSize);

        RandomNumberGenerator.Fill(nonce);

        using var aes = this.Aes();

        aes.Encrypt(nonce, plain, encrypted.AsSpan(NonceSize + TagSize), encrypted.AsSpan(NonceSize, TagSize), associated);

        return encrypted;
    }

    private byte[]? Open(byte[] encrypted, byte[] associated)
    {
        if (!this.Configured || encrypted.Length < NonceSize + TagSize)
            return null;

        var plain = new byte[encrypted.Length - NonceSize - TagSize];

        try
        {
            using var aes = this.Aes();

            aes.Decrypt(encrypted.AsSpan(0, NonceSize), encrypted.AsSpan(NonceSize + TagSize), encrypted.AsSpan(NonceSize, TagSize), plain, associated);

            return plain;
        }
        catch (CryptographicException)
        {
            CryptographicOperations.ZeroMemory(plain);

            return null;
        }
    }

    private static byte[] Associated(KeySource source)
    {
        return Encoding.UTF8.GetBytes(source.ToString());
    }

    private AesGcm Aes()
    {
        var key = this.Key();

        try
        {
            return new AesGcm(key, TagSize);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    private byte[] Key()
    {
        return Convert.FromBase64String(options.Value.EncryptionKey ?? throw new InvalidOperationException("The deployment has no key for the keys of the sources."));
    }

    private sealed record StoredSecret(string? ApiKey, string? ApiSecret);
}
