using EvilBrains.EvilStock.Domain.Trezor;

namespace EvilBrains.EvilStock.Tests.Trezor;

public class TrezorExportTests
{
    private static readonly DateOnly FirstDay = new(2000, 1, 1);

    private static readonly DateOnly LastDay = new(2026, 12, 31);

    [Test]
    public void ARowIsReadWithQuotesEighteenPlacesAndThePragueDay()
    {
        const string sent = "1767222000,\"Jan 1, 2026\",00:00:00,SENT,abc123,0.000000000000000021,ETH,addr9,,1.123456789012345678,ETH,\"1,234.56\",";
        const string received = "1767221999,\"Dec 31, 2025\",23:59:59,RECV,abc124,,,addr1,,2,BTC,,";

        var rows = TrezorExport.Parse($"{TrezorExport.Header}\n{sent}\n{received}", FirstDay, LastDay);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((rows[0].Type, rows[0].TransactionId, rows[0].Fee, rows[0].FeeUnit), Is.EqualTo((TrezorRowType.Sent, "abc123", 0.000000000000000021m, "ETH")));
            Assert.That((rows[0].Address, rows[0].Amount, rows[0].AmountUnit), Is.EqualTo(("addr9", 1.123456789012345678m, "ETH")));
            Assert.That(rows.Select(static row => row.Day), Is.EqualTo([new DateOnly(2026, 1, 1), new DateOnly(2025, 12, 31)]), "midnight in Prague starts the day");
            Assert.That(rows[1].Fee, Is.Zero);
        }
    }

    [TestCase("Timestamp;Date;Time", 1)]
    [TestCase("1767222000,,,JOINT,abc,,,addr1,,1,BTC,,", 2)]
    [TestCase("1767222000,,,UNKNOWN,abc,,,addr1,,1,BTC,,", 2)]
    [TestCase("1767222000,,,RECV,,,,addr1,,1,BTC,,", 2)]
    [TestCase("1767222000,,,RECV,ab-c,,,addr1,,1,BTC,,", 2)]
    [TestCase("1767222000,,,RECV,abc,,,addr1,,\"1,5\",BTC,,", 2)]
    [TestCase("1767222000,,,RECV,abc,,,addr1,,-1,BTC,,", 2)]
    [TestCase("1767222000,,,RECV,abc,,,addr1,,1,,,", 2)]
    [TestCase("1767222000,,,SENT,abc,0.1,,addr1,,1,BTC,,", 2)]
    [TestCase("x,,,RECV,abc,,,addr1,,1,BTC,,", 2)]
    [TestCase("1893456000,,,RECV,abc,,,addr1,,1,BTC,,", 2)]
    [TestCase("1767222000,,,RECV,abc,,,addr1,,1,BTC,", 2)]
    public void ARowTheImportDoesNotUnderstandRefusesTheFileByItsLine(string line, int expectedLine)
    {
        var text = line.StartsWith("Timestamp", StringComparison.Ordinal) ? line : $"{TrezorExport.Header}\n{line}";

        Assert.That(() => TrezorExport.Parse(text, FirstDay, LastDay), Throws.TypeOf<TrezorFormatException>().With.Property(nameof(TrezorFormatException.Line)).EqualTo(expectedLine));
    }
}
