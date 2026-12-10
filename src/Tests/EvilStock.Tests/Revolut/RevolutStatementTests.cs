using EvilBrains.EvilStock.Domain.Revolut;

namespace EvilBrains.EvilStock.Tests.Revolut;

public class RevolutStatementTests
{
    private static readonly DateOnly FirstDay = new(2000, 1, 1);

    private static readonly DateOnly LastDay = new(2026, 12, 31);

    [Test]
    public void EveryTypeIsReadWithThousandsAndAnySpaceBeforeThePeriod()
    {
        var rows = Parse(
            "BTC,Buy,0.00100000,\"2,000,000.00 CZK\",\"2,000.00 CZK\",30.00 CZK,\"Jan 3, 2024, 6:55:45 PM\"",
            "DOGE,Sell,\"1,250.5\",2.00 CZK,\"2,501.00 CZK\",37.52 CZK,\"Feb 1, 2024, 9:05:00 AM\"",
            "ETH,Send,0.5,\"50,000.00 CZK\",\"25,000.00 CZK\",10.00 CZK,\"Mar 1, 2024, 12:00:00 PM\"",
            "ETH,Stake,0.1,\"50,000.00 CZK\",\"5,000.00 CZK\",0.00 CZK,\"Mar 2, 2024, 1:00:00 AM\"",
            "ETH,Unstake,0.11,\"50,000.00 CZK\",\"5,500.00 CZK\",0.00 CZK,\"Mar 3, 2024, 1:00:00 AM\"",
            "DOT,Staking reward,0.01,,,,\"Mar 4, 2024, 1:00:00 AM\"",
            "BTC,Learn reward,0.0001,,,,\"Mar 5, 2024, 1:00:00 AM\"");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rows.Select(static row => row.Type), Is.EqualTo(Enum.GetValues<RevolutRowType>()));
            Assert.That(rows[0].Value, Is.EqualTo(new RevolutMoney(2000m, "CZK")));
            Assert.That(rows[0].Time, Is.EqualTo(new DateTime(2024, 1, 3, 18, 55, 45)));
            Assert.That(rows[1].Quantity, Is.EqualTo(1250.5m));
            Assert.That(rows[2].Time, Is.EqualTo(new DateTime(2024, 3, 1, 12, 0, 0)));
            Assert.That(rows[5].Value, Is.Null);
        }
    }

    [Test]
    public void IdenticalRowsHaveKeysByTheirOrder()
    {
        const string reward = "DOT,Staking reward,0.01,,,,\"Mar 4, 2024, 1:00:00 AM\"";

        var rows = Parse(reward, reward);
        var again = Parse(reward, reward);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rows[0].Key, Is.Not.EqualTo(rows[1].Key));
            Assert.That(again.Select(static row => row.Key), Is.EqualTo(rows.Select(static row => row.Key)), "a second upload has the same keys");
        }
    }

    [TestCase("Symbol;Type;Quantity;Price;Value;Fees;Date", 1)]
    [TestCase("BTC,Airdrop,1,,,,\"Mar 4, 2024, 1:00:00 AM\"", 2)]
    [TestCase("BTC,Buy,1,1.00 CZK,1.00,0.00 CZK,\"Mar 4, 2024, 1:00:00 AM\"", 2)]
    [TestCase("BTC,Buy,1,1.00 CZK,1.00 CZK,1.00 CZK,\"Mar 4, 2024, 1:00:00 AM\"", 2)]
    [TestCase("BTC,Buy,-1,1.00 CZK,1.00 CZK,0.00 CZK,\"Mar 4, 2024, 1:00:00 AM\"", 2)]
    [TestCase("BTC,Staking reward,1,,,,\"Mar 4, 2024, 1:00:00 AM", 2)]
    [TestCase("BTC,Staking reward,1,,,,\"2024-03-04 01:00:00\"", 2)]
    [TestCase("BTC,Staking reward,1,,,,\"Mar 4, 2027, 1:00:00 AM\"", 2)]
    [TestCase("B-C,Staking reward,1,,,,\"Mar 4, 2024, 1:00:00 AM\"", 2)]
    [TestCase("ETH,Send,1,1.00 CZK,2.00 USD,1.00 CZK,\"Mar 4, 2024, 1:00:00 AM\"", 2)]
    [TestCase("ZZZ,Buy,0.00000001,1.00 CZK,\"100,000.00 CZK\",0.00 CZK,\"Mar 4, 2024, 1:00:00 AM\"", 2)]
    [TestCase("ZZZ,Buy,0.000000001,1.00 CZK,1.00 CZK,0.00 CZK,\"Mar 4, 2024, 1:00:00 AM\"", 2)]
    [TestCase("ZZZ,Buy,1,1.00 CZK,\"1,000,000,000,000.00 CZK\",0.00 CZK,\"Mar 4, 2024, 1:00:00 AM\"", 2)]
    public void ARowTheImportDoesNotUnderstandRefusesTheFileByItsLine(string line, int expectedLine)
    {
        var text = line.StartsWith("Symbol", StringComparison.Ordinal) ? line : $"{RevolutStatement.Header}\n{line}\n";

        Assert.That(() => RevolutStatement.Parse(text, FirstDay, LastDay), Throws.TypeOf<RevolutFormatException>().With.Property(nameof(RevolutFormatException.Line)).EqualTo(expectedLine));
    }

    [Test]
    public void AFileWithTooManyCoinsIsRefused()
    {
        var lines = Enumerable.Range(0, RevolutStatement.MaxCoins + 1).Select(static coin => string.Create(CultureInfo.InvariantCulture, $"C{coin},Staking reward,1,,,,\"Mar 4, 2024, 1:00:00 AM\""));

        Assert.That(() => Parse([.. lines]), Throws.TypeOf<RevolutFormatException>().With.Property(nameof(RevolutFormatException.Line)).EqualTo(RevolutStatement.MaxCoins + 2));
    }

    [Test]
    public void TonAndGramRowsHaveOneKey()
    {
        var ton = Parse("TON,Staking reward,1,,,,\"Mar 4, 2024, 1:00:00 AM\"");
        var gram = Parse("GRAM,Staking reward,1,,,,\"Mar 4, 2024, 1:00:00 AM\"");

        Assert.That(gram[0].Key, Is.EqualTo(ton[0].Key), "a renamed coin brings its rows once");
    }

    private static IReadOnlyList<RevolutRow> Parse(params string[] lines)
    {
        return RevolutStatement.Parse($"{RevolutStatement.Header}\n{string.Join('\n', lines)}\n", FirstDay, LastDay);
    }
}
