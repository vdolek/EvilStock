using EvilBrains.EvilStock.Domain.Taxes;

namespace EvilBrains.EvilStock.Tests.Taxes;

public class ShareTaxRateTests
{
    [Test]
    public void TheMarginalRateSumsTheTaxAndEachInsuranceOnItsBase()
    {
        using (Assert.EnterMultipleScope())
        {
            Assert.That(ShareTaxRate.Marginal(ShareTaxRate.Defaults(ShareTaxMethod.Business)), Is.EqualTo(0.4581m), "23 % + 29,2 % × 55 % + 13,5 % × 50 %");
            Assert.That(ShareTaxRate.Marginal(ShareTaxRate.Defaults(ShareTaxMethod.Employment)), Is.EqualTo(0.346m));
            Assert.That(ShareTaxRate.Marginal(ShareTaxRate.Defaults(ShareTaxMethod.Business) with { AboveSocialMaximum = true }), Is.EqualTo(0.2975m), "no social insurance above its maximum base");
            Assert.That(ShareTaxRate.Marginal(ShareTaxRate.Defaults(ShareTaxMethod.Custom) with { IncomeTaxRate = 40, SocialRate = 10, SocialBase = 100 }), Is.EqualTo(0.4m), "a custom setting is its one rate");
        }
    }
}
