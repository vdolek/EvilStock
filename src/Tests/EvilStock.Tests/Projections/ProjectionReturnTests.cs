using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Projections;

namespace EvilBrains.EvilStock.Tests.Projections;

public class ProjectionReturnTests
{
    private const double Tolerance = 1e-12;

    private static readonly ProjectionBasis Basis = new(new DateOnly(2016, 12, 1), new DateOnly(2026, 11, 30), 120, Math.Log(1.2) / 12, 0.05, 0, 0, 0);

    [Test]
    public void ThePriorWeighsTheAssumptionsOfTheKindsByTheirValues()
    {
        // Three quarters in a fund at 7 %, a quarter in cash at 3 %; a sold stock has no weight.
        var expected = ProjectionReturn.Of(Basis, ProjectionModel.Prior, [new KindValue(AssetKind.Fund, 750), new KindValue(AssetKind.Currency, 250), new KindValue(AssetKind.Stock, 0)], ProjectionAssumptions.Default);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(expected.PriorLogReturn, Is.EqualTo(((0.75 * Math.Log(1.07)) + (0.25 * Math.Log(1.03))) / 12).Within(Tolerance));
            Assert.That(expected.PriorAnnualVolatility, Is.EqualTo(0.75 * 0.16).Within(Tolerance), "the volatility is the value-weighted mean of the kinds' volatilities");
        }
    }

    [Test]
    public void ASelectionWithoutValueTakesTheFundsAssumption()
    {
        var expected = ProjectionReturn.Of(Basis, ProjectionModel.Prior, [new KindValue(AssetKind.Currency, -100)], ProjectionAssumptions.Default);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(expected.PriorAnnualReturn, Is.EqualTo(0.07).Within(Tolerance));
            Assert.That(expected.PriorAnnualVolatility, Is.EqualTo(0.16).Within(Tolerance));
        }
    }

    [Test]
    public void TenYearsOfHistoryWeighAsMuchAsThePrior()
    {
        var expected = ProjectionReturn.Of(Basis, ProjectionModel.Anchored, [new KindValue(AssetKind.Crypto, 1)], ProjectionAssumptions.Default);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(expected.HistoryWeight, Is.EqualTo(0.5).Within(Tolerance));
            Assert.That(expected.MeanLogReturn, Is.EqualTo((Math.Log(1.2) + Math.Log(1.07)) / 24).Within(Tolerance), "the mean lies halfway between the history and the prior");
            Assert.That(expected.PriorAnnualReturn, Is.EqualTo(0.07).Within(Tolerance));
        }
    }

    [TestCase(12, 0.5)]
    [TestCase(60, 5d / 6)]
    public void TheAnchoredVolatilityLeansOnTheHistoryByItsLength(int months, double weight)
    {
        var basis = Basis with { Months = months };

        var expected = ProjectionReturn.Of(basis, ProjectionModel.Anchored, [new KindValue(AssetKind.Crypto, 1)], ProjectionAssumptions.Default);

        var prior = 0.70 / Math.Sqrt(12);
        var variance = (weight * basis.Deviation * basis.Deviation) + ((1 - weight) * prior * prior);

        Assert.That(expected.Deviation, Is.EqualTo(Math.Sqrt(variance)).Within(Tolerance), "the variances are weighed by the months against 12");
    }

    [Test]
    public void TheHistoryModelTakesTheHistorysMean()
    {
        var expected = ProjectionReturn.Of(Basis, ProjectionModel.History, [new KindValue(AssetKind.Crypto, 1)], ProjectionAssumptions.Default);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(expected.AnnualReturn, Is.EqualTo(0.2).Within(Tolerance));
            Assert.That(expected.Deviation, Is.EqualTo(Basis.Deviation), "the history takes its own volatility");
        }
    }

    [Test]
    public void ThePriorModelLeavesTheHistorysMeanOut()
    {
        var expected = ProjectionReturn.Of(Basis, ProjectionModel.Prior, [new KindValue(AssetKind.Crypto, 1)], ProjectionAssumptions.Default);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(expected.AnnualReturn, Is.EqualTo(0.07).Within(Tolerance));
            Assert.That(expected.Deviation, Is.EqualTo(0.70 / Math.Sqrt(12)).Within(Tolerance), "the prior alone takes the prior's volatility");
        }
    }

    [Test]
    public void TheUsersAssumptionsSetThePriorAndTheWeightOfTheHistory()
    {
        var assumptions = ProjectionAssumptions.Default with { Stock = new KindAssumption(0.10, 0.25), PriorMonths = 40 };

        var expected = ProjectionReturn.Of(Basis, ProjectionModel.Anchored, [new KindValue(AssetKind.Stock, 1)], assumptions);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(expected.PriorAnnualReturn, Is.EqualTo(0.10).Within(Tolerance));
            Assert.That(expected.PriorAnnualVolatility, Is.EqualTo(0.25).Within(Tolerance));
            Assert.That(expected.HistoryWeight, Is.EqualTo(0.75).Within(Tolerance), "120 months of history against 40 of the prior");
        }
    }
}
