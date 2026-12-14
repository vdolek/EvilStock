using EvilBrains.EvilStock.Business.Wallets;
using EvilBrains.EvilStock.Domain.Wallets;

namespace EvilBrains.EvilStock.Tests.Wallets;

public class WalletAddressFormatTests
{
    // The account of the BIP 84 test vector.
    private const string Zpub = "zpub6rFR7y4Q2AijBEqTUquhVz398htDFrtymD9xYYfG1m4wAcvPhXNfE3EfH1r1ADqtfSdVCToUG868RvUUkgDKf31mGDtKsAYz2oz2AGutZYs";

    // The same key as an xpub.
    private const string Xpub = "xpub6CatWdiZiodmUeTDp8LT5or8nmbKNcuyvz7WyksVFkKB4RHwCD3XyuvPEbvqAQY3rAPshWcMLoP2fMFMKHPJ4ZeZXYVUhLv1VMrjPC7PW6V";

    [TestCase(Zpub, Zpub)]
    [TestCase($" {Zpub} ", Zpub)]
    [TestCase(Xpub, null)]
    [TestCase("zpub6rFR7y4FgWBkzxYgaPmonnvn2GRw4mVQtYs5d4macWTWriFXGA9XUcxtPhk89h1ScnAXjmWJQqCCLJMbWGxWCR6nuXTk8w5f8B8cH1SqsVZ", null)]
    [TestCase("xpub661MyMwAqRbcFtXgS5sYJABqqG9YLmC4Q1Rdap9gSE8NqtwybGhePY2gZ29ESFjqJoCu1Rupje8YtGqsefD265TMg7usUDFdp6W1EGMcet8", null)]
    [TestCase("zpub6rFR7y4Q2AijBEqTUquhVz398htDFrtymD9xYYfG1m4wAcvPhXNfE3EfH1r1ADqtfSdVCToUG868RvUUkgDKf31mGDtKsAYz2oz2AGutZYt", null)]
    [TestCase("bc1qcr8te4kr609gcawutmrza0j4xv80jy8z306fyu", null)]
    public void BitcoinTakesTheZpubOfAHardenedAccount(string text, string? canonical)
    {
        Assert.That(WalletAddressFormat.CanonicalOrDefault(WalletNetwork.Bitcoin, text), Is.EqualTo(canonical));
    }

    [Test]
    public void BitcoinAddressesFollowBip84()
    {
        var account = WalletAddressFormat.BitcoinAccountKey(Zpub);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(WalletAddressFormat.BitcoinAddress(account, change: false, 0), Is.EqualTo("bc1qcr8te4kr609gcawutmrza0j4xv80jy8z306fyu"));
            Assert.That(WalletAddressFormat.BitcoinAddress(account, change: false, 1), Is.EqualTo("bc1qnjg0jd8228aq7egyzacy8cys3knf9xvrerkf9g"));
            Assert.That(WalletAddressFormat.BitcoinAddress(account, change: true, 0), Is.EqualTo("bc1q8c6fshw2dlwun7ekn9qwf37cu2rn755upcp6el"));
        }
    }

    [TestCase("0x5aAeb6053F3E94C9b9A09f33669435E7Ef1BeAed", "0x5aAeb6053F3E94C9b9A09f33669435E7Ef1BeAed")]
    [TestCase("0xfb6916095ca1df60bb79ce92ce3ea74c37c5d359", "0xfB6916095ca1df60bB79Ce92cE3Ea74c37c5d359")]
    [TestCase("0xDBF03B407C01E7CD3CBEA99509D93F8DDDC8C6FB", "0xdbF03B407c01E7cD3CBea99509d93f8DDDC8C6FB")]
    [TestCase("0xD1220A0cf47c7B9Be7A2E6BA89F429762e7b9aDb", "0xD1220A0cf47c7B9Be7A2E6BA89F429762e7b9aDb")]
    [TestCase("0xD1220A0cf47c7B9Be7A2E6BA89F429762e7b9adb", null)]
    [TestCase("0xD1220A0cf47c7B9Be7A2E6BA89F429762e7b9aD", null)]
    [TestCase("D1220A0cf47c7B9Be7A2E6BA89F429762e7b9aDb00", null)]
    [TestCase("0xG1220A0cf47c7B9Be7A2E6BA89F429762e7b9aDb", null)]
    public void EvmAddressesCarryTheEip55Checksum(string text, string? canonical)
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(WalletAddressFormat.CanonicalOrDefault(WalletNetwork.Ethereum, text), Is.EqualTo(canonical));
            Assert.That(WalletAddressFormat.CanonicalOrDefault(WalletNetwork.BnbSmartChain, text), Is.EqualTo(canonical));
        }
    }

    [TestCase("4wBqpZM9xaSheZzJSMawUKKwhdpChKbZ5eu5ky4Vigw", true)]
    [TestCase("thX6LZfHDZZKUs92febYZhYRcXddmzfzF2NvTkPNE", false)]
    [TestCase("4wBqpZM9xaSheZzJSMawUKKwhdpChKbZ5eu5ky4Vig0", false)]
    [TestCase("0x5aAeb6053F3E94C9b9A09f33669435E7Ef1BeAed", false)]
    public void SolanaTakesAPublicKeyOf32Bytes(string text, bool valid)
    {
        Assert.That(WalletAddressFormat.CanonicalOrDefault(WalletNetwork.Solana, text), Is.EqualTo(valid ? text : null));
    }

    [TestCase("rw9is2ci5BVAnbnTnEragmZNZWbjDP4Sba", true)]
    [TestCase("rw9is2ci5BVAnbnTnEragmZNZWbjDP4Sbb", false)]
    [TestCase("XVLhHMPHU98es4dbozjVtdWzVrDjtV18pX8yuPT7y4xaEHi", false)]
    [TestCase("rw9is2ci5BVAnbnTnEragmZNZWbjDP4Sb0", false)]
    public void XrpTakesAClassicAddress(string text, bool valid)
    {
        Assert.That(WalletAddressFormat.CanonicalOrDefault(WalletNetwork.Xrp, text), Is.EqualTo(valid ? text : null));
    }
}
