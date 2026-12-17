using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Tests.Investments;

public class AssetNamesTests
{
    [TestCase(AssetKind.Currency, "EUR", "Euro offered by the source", "Euro")]
    [TestCase(AssetKind.Currency, "XYZ", null, "XYZ")]
    [TestCase(AssetKind.Fund, "ABC GY", "Example Fund", "Example Fund")]
    [TestCase(AssetKind.Crypto, "ABC", null, "ABC")]
    public void ACurrencyHasAFixedNameAndAnotherAssetItsStoredOneOrItsSymbol(AssetKind kind, string symbol, string? name, string shown)
    {
        Assert.That(AssetNames.Display(kind, symbol, name), Is.EqualTo(shown));
    }

    [Test]
    public void ANameIsTrimmedAndCutToItsLimit()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(AssetNames.ParseOrDefault("  Example  "), Is.EqualTo("Example"));
            Assert.That(AssetNames.ParseOrDefault("   "), Is.Null);
            Assert.That(AssetNames.ParseOrDefault(new string('a', AssetNames.MaxLength + 5)), Has.Length.EqualTo(AssetNames.MaxLength));
        }
    }
}
