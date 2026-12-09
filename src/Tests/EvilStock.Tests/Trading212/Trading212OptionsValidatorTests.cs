using EvilBrains.EvilStock.Business.Trading212;

namespace EvilBrains.EvilStock.Tests.Trading212;

public class Trading212OptionsValidatorTests
{
    [Test]
    public void AKeyWithoutItsSecretOrAnotherHostFails()
    {
        var validator = new Trading212OptionsValidator();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(validator.Validate(name: null, new Trading212Options()).Succeeded, Is.True, "no key leaves the source off");
            Assert.That(validator.Validate(name: null, new Trading212Options { ApiKey = "key", ApiSecret = "secret" }).Succeeded, Is.True);
            Assert.That(validator.Validate(name: null, new Trading212Options { ApiKey = "key" }).Failed, Is.True);
            Assert.That(validator.Validate(name: null, new Trading212Options { ApiKey = "key", ApiSecret = "secret", BaseUrl = new Uri("https://example.com/") }).Failed, Is.True);
        }
    }
}
