using EvilBrains.EvilStock.Domain.Greetings;

namespace EvilBrains.EvilStock.Tests.Greetings;

public class GreetingTextTests
{
    [Test]
    public void TheTextIsTrimmed()
    {
        Assert.That(GreetingText.ParseOrDefault("  Ahoj \t"), Is.EqualTo("Ahoj"));
    }

    [TestCase("")]
    [TestCase("   ")]
    [TestCase("\t\n")]
    public void AnEmptyTextIsRejected(string text)
    {
        Assert.That(GreetingText.ParseOrDefault(text), Is.Null, "nothing is left after trimming");
    }

    [Test]
    public void TheLengthLimitHolds()
    {
        var longest = new string('a', GreetingText.MaxLength);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(GreetingText.ParseOrDefault(longest), Is.EqualTo(longest));
            Assert.That(GreetingText.ParseOrDefault(longest + "a"), Is.Null, "a text over the limit is rejected");
            Assert.That(GreetingText.ParseOrDefault($" {longest} "), Is.EqualTo(longest), "the limit applies to the trimmed text");
        }
    }
}
