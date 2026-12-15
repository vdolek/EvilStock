using EvilBrains.EvilStock.Business.Trading212;

namespace EvilBrains.EvilStock.Tests.Trading212;

public class Trading212OptionsValidatorTests
{
    [Test]
    public void AnotherHostFails()
    {
        var validator = new Trading212OptionsValidator();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(validator.Validate(name: null, new Trading212Options()).Succeeded, Is.True);
            Assert.That(validator.Validate(name: null, new Trading212Options { BaseUrl = new Uri("https://example.com/") }).Failed, Is.True, "the key goes only to Trading 212");
        }
    }
}
