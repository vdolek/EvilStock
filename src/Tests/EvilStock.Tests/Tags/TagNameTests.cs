using EvilBrains.EvilStock.Domain.Tags;

namespace EvilBrains.EvilStock.Tests.Tags;

public class TagNameTests
{
    [TestCase("  Akcie  ", "Akcie")]
    [TestCase("   ", null)]
    [TestCase("Ak\u0000cie", null)]
    [TestCase("Ak\ncie", null)]
    public void ANameIsTrimmedAndRefusedWithAControlCharacter(string name, string? expected)
    {
        Assert.That(TagName.ParseOrDefault(name), Is.EqualTo(expected));
    }
}
