using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using EvilBrains.EvilStock.Domain.SourceKeys;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.SourceKeys;

/// <summary>
/// AES-256-GCM with a random nonce per encryption. The source is the associated data, so a secret holds only for the
/// source it was saved for.
/// </summary>
internal sealed class SourceKeyCipher(IOptions<SourceKeyOptions> options) : ISourceKeyCipher
{
    private const int NonceSize = 12;

    private const int TagSize = 16;

    public bool Configured => options.Value.EncryptionKey is not null;

    public byte[] Encrypt(KeySource source, SourceSecret secret)
    {
        var plain = JsonSerializer.SerializeToUtf8Bytes(new StoredSecret(secret.ApiKey, secret.ApiSecret));
        var encrypted = new byte[NonceSize + TagSize + plain.Length];
        var nonce = encrypted.AsSpan(0, NonceSize);

        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(this.Key(), TagSize);

        aes.Encrypt(nonce, plain, encrypted.AsSpan(NonceSize + TagSize), encrypted.AsSpan(NonceSize, TagSize), Associated(source));
        CryptographicOperations.ZeroMemory(plain);

        return encrypted;
    }

    public SourceSecret? Decrypt(KeySource source, byte[] encrypted)
    {
        if (!this.Configured || encrypted.Length < NonceSize + TagSize)
            return null;

        var plain = new byte[encrypted.Length - NonceSize - TagSize];

        try
        {
            using var aes = new AesGcm(this.Key(), TagSize);

            aes.Decrypt(encrypted.AsSpan(0, NonceSize), encrypted.AsSpan(NonceSize + TagSize), encrypted.AsSpan(NonceSize, TagSize), plain, Associated(source));

            var stored = JsonSerializer.Deserialize<StoredSecret>(plain);

            return stored is { ApiKey: { } apiKey } ? new SourceSecret { ApiKey = apiKey, ApiSecret = stored.ApiSecret } : null;
        }
        catch (CryptographicException)
        {
            return null;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plain);
        }
    }

    private static byte[] Associated(KeySource source)
    {
        return Encoding.UTF8.GetBytes(source.ToString());
    }

    private byte[] Key()
    {
        return Convert.FromBase64String(options.Value.EncryptionKey ?? throw new InvalidOperationException("The deployment has no key for the keys of the sources."));
    }

    private sealed record StoredSecret(string? ApiKey, string? ApiSecret);
}
