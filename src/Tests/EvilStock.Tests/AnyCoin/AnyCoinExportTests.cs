using EvilBrains.EvilStock.Domain.AnyCoin;

namespace EvilBrains.EvilStock.Tests.AnyCoin;

public class AnyCoinExportTests
{
    private static readonly DateOnly FirstDay = new(2000, 1, 1);

    private static readonly DateOnly LastDay = new(2026, 12, 31);

    [Test]
    public void APurchaseIsReadWithItsPaymentInHellers()
    {
        var row = AnyCoinExport.Parse($"{AnyCoinExport.Header}\n1234567,5. 9. 2025 9:03:12,BTC/CZK,BUY,0.00123456,2345678.9012345678,,,,,,\n", FirstDay, LastDay).Single();

        Assert.That((row.Line, row.Uid, row.Day, row.Coin, row.Quantity, row.Paid), Is.EqualTo((2, "1234567", new DateOnly(2025, 9, 5), "BTC", 0.00123456m, 2895.88m)));
    }

    [TestCase("UID;DATE", 1)]
    [TestCase("1,5. 9. 2025 9:03:12,BTC/CZK,SELL,1,1,,,,,,", 2)]
    [TestCase("1,5. 9. 2025 9:03:12,BTC/EUR,BUY,1,1,,,,,,", 2)]
    [TestCase("1,2025-09-05 09:03:12,BTC/CZK,BUY,1,1,,,,,,", 2)]
    [TestCase("1,5. 9. 2025 9:03:12,BTC/CZK,BUY,0,1,,,,,,", 2)]
    [TestCase("1,5. 9. 2025 9:03:12,BTC/CZK,BUY,\"1,5\",1,,,,,,", 2)]
    [TestCase(",5. 9. 2025 9:03:12,BTC/CZK,BUY,1,1,,,,,,", 2)]
    [TestCase("1,5. 9. 2025 9:03:12,BTC/CZK,BUY,1,1,5,CZK,,,,", 2)]
    [TestCase("1,5. 9. 2025 9:03:12,BTC/CZK,BUY,9999999999,9999999999,,,,,,", 2)]
    [TestCase("1,5. 9. 2025 9:03:12,BTC/CZK,BUY,1,1,,,,,,\n1,5. 9. 2025 9:03:13,BTC/CZK,BUY,1,1,,,,,,", 3)]
    public void ARowTheImportDoesNotUnderstandRefusesTheFileByItsLine(string line, int expectedLine)
    {
        var text = line.StartsWith("UID", StringComparison.Ordinal) ? line : $"{AnyCoinExport.Header}\n{line}";

        Assert.That(() => AnyCoinExport.Parse(text, FirstDay, LastDay), Throws.TypeOf<AnyCoinFormatException>().With.Property(nameof(AnyCoinFormatException.Line)).EqualTo(expectedLine));
    }
}
