using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;

namespace EvilBrains.EvilStock.Tests.Portu;

public class PortuCsvTests
{
    [Test]
    public void ARowReadsCzechNumbersAndDates()
    {
        var row = Parse(File("05.01.2026;Main;Vklad z bankovního účtu;;;;;;12 345,67;CZK;;"))[0];

        using (Assert.EnterMultipleScope())
        {
            Assert.That(row.Day, Is.EqualTo(new DateOnly(2026, 1, 5)));
            Assert.That(row.Kind, Is.EqualTo(TransactionKind.Deposit));
            Assert.That(row.Value, Is.EqualTo(12345.67m), "thousands are separated by a no-break space");
            Assert.That(row.Line, Is.EqualTo(2), "the header is line 1");
        }
    }

    [TestCase("Vklad z bankovního účtu", ";;;;;;100,00;CZK", TransactionKind.Deposit)]
    [TestCase("Výběr na bankovní účet – odesláno", ";;;;;;-100,00;CZK", TransactionKind.Withdrawal)]
    [TestCase("Nákup – ABC GY – 2 kusy", ";ABC GY;IE0000000001;2,0000;;50,0000;-100,00;EUR", TransactionKind.Buy)]
    [TestCase("Prodej – ABC GY – 2 kusy", ";ABC GY;IE0000000001;2,0000;;50,0000;100,00;EUR", TransactionKind.Sell)]
    [TestCase("Forex nákup – EUR/CZK", ";;;;EUR/CZK;;4,00;EUR", TransactionKind.CurrencyExchange)]
    [TestCase("Forex prodej – CZK/EUR", ";;;;CZK/EUR;;-100,00;CZK", TransactionKind.CurrencyExchange)]
    [TestCase("Dividenda – ABC GY", ";ABC GY;IE0000000001;;;;-0,10;EUR", TransactionKind.Dividend)]
    [TestCase("Navrácení kapitálu – ABC GY", ";ABC GY;IE0000000001;;;;0,10;EUR", TransactionKind.CapitalReturn)]
    [TestCase("Poplatek – leden 2026", ";;;;leden 2026;;-10,00;CZK", TransactionKind.Fee)]
    [TestCase("Sleva na poplatku – leden 2026", ";;;;leden 2026;;4,00;CZK", TransactionKind.Fee)]
    [TestCase("Poplatek za předčasný výběr", ";;;;leden 2026;;-10,00;CZK", TransactionKind.Fee)]
    [TestCase("Převod do Other", ";;;;;;-100,00;CZK", TransactionKind.TransferOut)]
    [TestCase("Převod z Other – ABC GY – 2 kusy", ";ABC GY;IE0000000001;2,0000;;50,0000;100,00;EUR", TransactionKind.TransferIn)]
    public void EveryTypeOfPortuMapsToAKind(string type, string rest, TransactionKind kind)
    {
        var row = Parse(File($"05.01.2026;Main;{type}{rest};;"))[0];

        Assert.That(row.Kind, Is.EqualTo(kind));
    }

    [Test]
    public void ADividendReadsItsGrossAmount()
    {
        var rows = Parse(File(
            "05.01.2026;Main;Dividenda – ABC GY;ABC GY;IE0000000001;;;;0,85;EUR;15 %;1,00",
            "06.01.2026;Main;Dividenda – ABC GY;ABC GY;IE0000000001;;;;0,85;EUR;;"));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rows[0].Gross, Is.EqualTo(1.00m));
            Assert.That(rows[1].Gross, Is.Null, "an empty column has no gross amount");
        }
    }

    [Test]
    public void ATransferNamesTheOtherPortfolio()
    {
        var row = Parse(File("05.01.2026;Main;Převod z Old (DIP) – ABC GY – 2 kusy;ABC GY;IE0000000001;2,0000;;50,0000;100,00;EUR;;"))[0];

        Assert.That(row.Counterparty, Is.EqualTo("Old (DIP)"));
    }

    [Test]
    public void ATransferNamesTheOtherPortfolioTrimmed()
    {
        Assert.That(PortuCsv.CounterpartyOrDefault("Převod do  Old (DIP)  – ABC GY – 2 kusy"), Is.EqualTo("Old (DIP)"), "pairing compares the name as stored");
    }

    [Test]
    public void IdenticalRowsOfADayGetTheirOwnKeys()
    {
        const string fee = "05.01.2026;Main;Poplatek – leden 2026;;;;leden 2026;;-10,00;CZK;;";

        var rows = Parse(File(fee, fee, "05.01.2026;Other;Poplatek – leden 2026;;;;leden 2026;;-10,00;CZK;;"));
        var again = Parse(File(fee));

        using (Assert.EnterMultipleScope())
        {
            Assert.That(rows.Select(static row => row.DedupeKey), Is.Unique);
            Assert.That(again[0].DedupeKey, Is.EqualTo(rows[0].DedupeKey), "a second upload yields the same key");
        }
    }

    [TestCase("05.01.2026;Main;Úrok – leden;;;;;;1,00;CZK;;", TestName = "An unknown type")]
    [TestCase("2026-01-05;Main;Vklad z bankovního účtu;;;;;;1,00;CZK;;", TestName = "A date of another format")]
    [TestCase("05.01.2026;Main;Vklad z bankovního účtu;;;;;;1,00;CZK;", TestName = "A row of 11 columns")]
    [TestCase("05.01.2026;Main;Vklad z bankovního účtu;;;;;;abc;CZK;;", TestName = "A value that is no number")]
    [TestCase("05.01.2026;Main;Vklad z bankovního účtu;;;;;;-1,00;CZK;;", TestName = "A negative deposit")]
    [TestCase("05.01.2026;Main;Vklad z bankovního účtu;;;;;;1,00;Kč;;", TestName = "A currency that is no code")]
    [TestCase("05.01.2026;Main;Nákup – ABC GY;ABC GY;IE0000000001;;;50,0000;-100,00;EUR;;", TestName = "A buy without units")]
    [TestCase("05.01.2026;Main;Poplatek;;;1,0000;;;-1,00;CZK;;", TestName = "A cash row with units")]
    [TestCase("05.01.2026; ;Poplatek;;;;;;-1,00;CZK;;", TestName = "A row without a portfolio")]
    [TestCase("05.01.1999;Main;Vklad z bankovního účtu;;;;;;1,00;CZK;;", TestName = "A day before 2000")]
    [TestCase("05.02.2026;Main;Vklad z bankovního účtu;;;;;;1,00;CZK;;", TestName = "A day after today")]
    [TestCase("05.01.2026;Main;Poplatek;;;;\u0000;;-1,00;CZK;;", TestName = "A control character")]
    [TestCase("05.01.2026;Main;Vklad z bankovního účtu;;;;;;10000000000000000000,00;CZK;;", TestName = "A number beyond the database")]
    [TestCase("05.01.2026;Main;Vklad z bankovního účtu;;;;;;1000000000000,00;CZK;;", TestName = "A number of a trillion")]
    [TestCase("05.01.2026;Main;Nákup – ABC GY;ABC GY;IE0000000001;0,000000001;;50,0000;-100,00;EUR;;", TestName = "Units of more than 8 decimal places")]
    [TestCase("05.01.2026;Main – DIP;Poplatek;;;;;;-1,00;CZK;;", TestName = "A portfolio named with the separator of the type")]
    [TestCase("05.01.2026;Main;Dividenda – ABC GY;ABC GY;IE0000000001;;;;0,85;EUR;15 %;abc", TestName = "A gross dividend that is no number")]
    public void ARowTheImportDoesNotUnderstandRefusesTheFile(string bad)
    {
        var exception = Assert.Throws<PortuFormatException>(() => Parse(File("05.01.2026;Main;Vklad z bankovního účtu;;;;;;1,00;CZK;;", bad)));

        Assert.That(exception.Line, Is.EqualTo(3));
    }

    [Test]
    public void AnotherHeaderRefusesTheFile()
    {
        var exception = Assert.Throws<PortuFormatException>(static () => Parse("Date;Name\r\n"));

        Assert.That(exception.Line, Is.EqualTo(1));
    }

    private static IReadOnlyList<PortuRow> Parse(string text)
    {
        return PortuCsv.Parse(text, new DateOnly(2000, 1, 1), new DateOnly(2026, 1, 31));
    }

    private static string File(params string[] rows)
    {
        return "﻿" + PortuCsv.Header + "\r\n" + string.Join("\r\n", rows) + "\r\n";
    }
}
