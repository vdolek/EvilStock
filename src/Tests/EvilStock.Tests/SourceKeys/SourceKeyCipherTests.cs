using System.Text;
using EvilBrains.EvilStock.Business.SourceKeys;
using EvilBrains.EvilStock.Domain.SourceKeys;
using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Tests.SourceKeys;

public class SourceKeyCipherTests
{
    private static readonly SourceSecret Secret = new() { ApiKey = "api-key-123", ApiSecret = "api-secret-456" };

    [Test]
    public void ASecretDecryptsOnlyWithItsKeyAndForItsSource()
    {
        var cipher = Cipher(EncryptionKeys.Of(1));
        var encrypted = cipher.Encrypt(KeySource.Trading212, Secret);
        var decrypted = cipher.Decrypt(KeySource.Trading212, encrypted);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((decrypted?.ApiKey, decrypted?.ApiSecret), Is.EqualTo(("api-key-123", "api-secret-456")));
            Assert.That(Encoding.UTF8.GetString(encrypted), Does.Not.Contain("api-key-123"), "the stored bytes hold no key in plain");
            Assert.That(cipher.Decrypt(KeySource.NodeReal, encrypted), Is.Null, "a secret holds only for the source it was saved for");
            Assert.That(Cipher(EncryptionKeys.Of(2)).Decrypt(KeySource.Trading212, encrypted), Is.Null, "another key of the deployment reads nothing");
            Assert.That(Cipher(encryptionKey: null).Decrypt(KeySource.Trading212, encrypted), Is.Null, "without a key of the deployment nothing is read");
            Assert.That(cipher.Encrypt(KeySource.Trading212, Secret), Is.Not.EqualTo(encrypted), "every encryption has its own nonce");
        }
    }

    [Test]
    public void OnlyThirtyTwoBytesInBase64AreAKey()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(SourceKeyOptions.IsValid(new SourceKeyOptions { EncryptionKey = EncryptionKeys.Of(1) }), Is.True);
            Assert.That(SourceKeyOptions.IsValid(new SourceKeyOptions { EncryptionKey = " " }), Is.True, "blank leaves the keys unread");
            Assert.That(SourceKeyOptions.IsValid(new SourceKeyOptions { EncryptionKey = Convert.ToBase64String(new byte[16]) }), Is.False);
            Assert.That(SourceKeyOptions.IsValid(new SourceKeyOptions { EncryptionKey = "not base64" }), Is.False);
        }
    }

    private static SourceKeyCipher Cipher(string? encryptionKey)
    {
        return new SourceKeyCipher(Options.Create(new SourceKeyOptions { EncryptionKey = encryptionKey }));
    }
}
