using System.Text;
using EvilBrains.EvilStock.Api.Contract.Investments;
using EvilBrains.EvilStock.Api.Contract.Portu;
using EvilBrains.EvilStock.Business.ImportRuns;
using EvilBrains.EvilStock.Business.Lock;
using EvilBrains.EvilStock.Business.Portu;
using EvilBrains.EvilStock.Business.Prices;
using EvilBrains.EvilStock.Data.Entities;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.Portu;
using EvilBrains.EvilStock.Tests.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace EvilBrains.EvilStock.Tests.Portu;

public class PortuImportServiceTests
{
    private const string Deposit = "05.01.2026;Main;Vklad z bankovního účtu;;;;;;1 000,00;CZK;;";

    private const string Fee = "06.01.2026;Main;Poplatek – leden 2026;;;;leden 2026;;-10,00;CZK;;";

    private PriceDownloadSignal signal = null!;

    private string connectionString = null!;

    [OneTimeSetUp]
    public async Task CreateDatabase()
    {
        this.connectionString = await TestDatabase.CreateMigratedDatabase("portu_import");
    }

    [SetUp]
    public async Task ClearAccounts()
    {
        this.signal = new PriceDownloadSignal();

        await using var context = TestDatabase.CreateContext(this.connectionString);
        await context.Entries.ExecuteDeleteAsync();
        await context.Transactions.ExecuteDeleteAsync();
        await context.RawRecords.ExecuteDeleteAsync();
        await context.ImportRuns.ExecuteDeleteAsync();
        await context.Prices.ExecuteDeleteAsync();
        await context.Portfolios.ExecuteDeleteAsync();
        await context.Accounts.ExecuteDeleteAsync();
        await context.Assets
            .Where(static asset => asset.Id != Asset.CzkId && asset.Id != Asset.EurId && asset.Id != Asset.UsdId)
            .ExecuteDeleteAsync();
    }

    [Test]
    public async Task AnImportAddsThePortfoliosAssetsAndTransactionsOfTheFile()
    {
        var accountId = await this.CreateAccount(Platform.Portu, "Classic");

        var item = await this.Import(
            accountId,
            Deposit,
            "05.01.2026;Main;Forex prodej – CZK/GBP;;;;CZK/GBP;;-500,00;CZK;;",
            "05.01.2026;Main;Forex nákup – GBP/CZK;;;;GBP/CZK;;17,00;GBP;;",
            "06.01.2026;Main;Nákup – ABC LN – 2 kusy;ABC LN;IE0000000001;2,0000;;8,0000;-16,00;GBP;;",
            "06.01.2026;Main;Nákup – XYZ CP – 1 kus;XYZ CP;CZ0000000001;1,0000;;400,0000;-400,00;CZK;;");

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var assets = await context.Assets
            .Where(static asset => asset.Id != Asset.CzkId && asset.Id != Asset.EurId && asset.Id != Asset.UsdId)
            .OrderBy(static asset => asset.Symbol)
            .Select(static asset => new { asset.Symbol, asset.PriceSource, asset.PriceSymbol, Quote = asset.QuoteAsset!.Symbol })
            .ToListAsync();
        var buy = await context.Transactions
            .Where(static transaction => transaction.Note!.StartsWith("Nákup – ABC"))
            .Select(static transaction => new { Entries = transaction.Entries.Select(static entry => entry.Quantity).Order().ToList(), transaction.RawRecord!.Line })
            .SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(item.NewTransactions, Is.EqualTo(5));
            Assert.That(item.NewPortfolios, Is.EqualTo(["Main"]));
            Assert.That(item.NewAssetsWithoutPriceSource, Is.EqualTo(["XYZ CP"]), "a fund Yahoo does not carry has no price source");
            Assert.That(assets[0], Is.EqualTo(new { Symbol = "ABC LN", PriceSource = PriceSource.Yahoo, PriceSymbol = (string?)"ABC.L", Quote = "GBP" }));
            Assert.That(assets[1], Is.EqualTo(new { Symbol = "GBP", PriceSource = PriceSource.Cnb, PriceSymbol = (string?)"GBP", Quote = "CZK" }));
            Assert.That(assets[2], Is.EqualTo(new { Symbol = "XYZ CP", PriceSource = PriceSource.None, PriceSymbol = (string?)null, Quote = "CZK" }));
            Assert.That(buy.Entries, Is.EqualTo([-16m, 2m]), "a buy pays the value and adds the units");
            Assert.That(buy.Line, Is.EqualTo(5));
        }
    }

    [Test]
    public async Task ADividendNamesTheFundOfAnEarlierFileAndNoneForAFundNotHeld()
    {
        var accountId = await this.CreateAccount(Platform.Portu, "Classic");

        await this.Import(accountId, "06.01.2026;Main;Nákup – ABC GY – 2 kusy;ABC GY;IE0000000001;2,0000;;50,0000;-100,00;EUR;;");
        await this.Import(
            accountId,
            "10.02.2026;Main;Dividenda – ABC GY;ABC GY;IE0000000001;;;;0,10;EUR;;",
            "10.02.2026;Main;Navrácení kapitálu – XYZ GY;XYZ GY;IE0000000002;;;;0,20;EUR;;");

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var subjects = await context.Transactions
            .Where(static transaction => transaction.Kind == TransactionKind.Dividend || transaction.Kind == TransactionKind.CapitalReturn)
            .OrderBy(static transaction => transaction.Kind)
            .Select(static transaction => transaction.SubjectAsset == null ? null : transaction.SubjectAsset.Symbol)
            .ToListAsync();

        Assert.That(subjects, Is.EqualTo(["ABC GY", null]));
    }

    [Test]
    public async Task ADividendStoresItsGrossAmountInItsCurrency()
    {
        var accountId = await this.CreateAccount(Platform.Portu, "Classic");

        await this.Import(accountId, "10.02.2026;Main;Dividenda – ABC GY;ABC GY;IE0000000001;;;;0,85;EUR;15 %;1,00");

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var dividend = await context.Transactions
            .Where(static transaction => transaction.Kind == TransactionKind.Dividend)
            .Select(static transaction => new { transaction.GrossAmount, Currency = transaction.GrossAsset!.Symbol })
            .SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(dividend.GrossAmount, Is.EqualTo(1.00m));
            Assert.That(dividend.Currency, Is.EqualTo("EUR"));
        }
    }

    [Test]
    public async Task ARepeatedOrOverlappingUploadAddsOnlyRowsItDidNotBring()
    {
        var accountId = await this.CreateAccount(Platform.Portu, "Classic");

        await this.Import(accountId, Fee, Deposit);

        var repeated = await this.Import(accountId, Fee, Deposit);
        var overlapping = await this.Import(accountId, "07.01.2026;Main;Poplatek – leden 2026;;;;leden 2026;;-10,00;CZK;;", Fee, Fee, Deposit);

        await using var context = TestDatabase.CreateContext(this.connectionString);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(repeated.NewTransactions, Is.Zero);
            Assert.That(repeated.KnownTransactions, Is.EqualTo(2));
            Assert.That(overlapping.NewTransactions, Is.EqualTo(2), "a second identical fee of a day is a fee of its own");
            Assert.That(await context.Transactions.CountAsync(), Is.EqualTo(4));
        }
    }

    [Test]
    public async Task TransfersArePairedWithinAnAccountAndWithAnotherAccountsLaterFile()
    {
        var classicId = await this.CreateAccount(Platform.Portu, "Classic");
        var pensionId = await this.CreateAccount(Platform.Portu, "Pension");

        var first = await this.Import(
            classicId,
            "05.01.2026;Main;Převod do Other – ABC GY – 2 kusy;ABC GY;IE0000000001;2,0000;;50,0000;-100,00;EUR;;",
            "05.01.2026;Other;Převod z Main – ABC GY – 2 kusy;ABC GY;IE0000000001;2,0000;;50,0000;100,00;EUR;;",
            "05.01.2026;Main;Převod do Other;;;;;;-30,00;CZK;;",
            "05.01.2026;Other;Převod z Main;;;;;;30,00;CZK;;",
            "06.01.2026;Main;Převod do Main (DIP);;;;;;-40,00;CZK;;",
            "06.01.2026;Main;Převod do Other;;;;;;-40,00;CZK;;",
            "07.01.2026;Main;Nákup – ABC GY – 2 kusy;ABC GY;IE0000000001;2,0000;;50,0000;-100,00;EUR;;",
            "07.01.2026;Main;Vklad z bankovního účtu;;;;;;100,00;CZK;;");
        var second = await this.Import(pensionId, "06.01.2026;Main (DIP);Převod z Main;;;;;;40,00;CZK;;");

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var pairs = await context.Transactions
            .Where(static transaction => transaction.TransferOutTransactionId != null)
            .Select(static transaction => new { Out = transaction.TransferOutTransaction!.Portfolio!.Name, In = transaction.Portfolio!.Name, transaction.Day })
            .ToListAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(first.PairedTransfers, Is.EqualTo(2));
            Assert.That(first.UnpairedTransfers, Has.Count.EqualTo(2), "a transfer to a portfolio without its side waits");
            Assert.That(
                first.UnpairedTransfers,
                Has.Member(new UnpairedTransferItem { Day = new DateOnly(2026, 1, 6), Portfolio = "Main", Kind = TransactionKind.TransferOut, Symbol = "CZK", Counterparty = "Main (DIP)" }));
            Assert.That(second.PairedTransfers, Is.EqualTo(1));
            Assert.That(second.UnpairedTransfers.Select(static transfer => transfer.Counterparty), Is.EqualTo(["Other"]));
            Assert.That(pairs.Count(static pair => pair is { Out: "Main", In: "Main (DIP)" }), Is.EqualTo(1));
        }
    }

    [Test]
    public async Task APortfolioOfAnotherPortuAccountRefusesTheWholeFile()
    {
        var classicId = await this.CreateAccount(Platform.Portu, "Classic");
        var pensionId = await this.CreateAccount(Platform.Portu, "Pension");

        await this.Import(classicId, Deposit);

        var result = await this.Service().ImportPortu(pensionId, Stream("06.01.2026;Pension;Vklad z bankovního účtu;;;;;;1,00;CZK;;", Deposit), acceptMissing: false, CancellationToken.None);

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var run = await context.ImportRuns
            .Where(run => run.AccountId == pensionId)
            .SingleAsync();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(result.Value, Is.TypeOf<PortuImportRejection>());
            Assert.That(await context.Portfolios.CountAsync(), Is.EqualTo(1), "nothing of the refused file is kept");
            Assert.That(run.Outcome, Is.EqualTo(ImportOutcome.Failed));
        }
    }

    [Test]
    public async Task AnAccountOfAnotherPlatformTakesNoPortuFile()
    {
        var accountId = await this.CreateAccount(Platform.Revolut, "Crypto");

        var result = await this.Service().ImportPortu(accountId, Stream(Deposit), acceptMissing: false, CancellationToken.None);

        Assert.That(result.Value, Is.EqualTo(PortuImportFailure.NotPortuAccount));
    }

    [Test]
    public async Task AFundTheAccountHoldsBelowZeroAfterAnImportIsAWarning()
    {
        var accountId = await this.CreateAccount(Platform.Portu, "Classic");

        var balanced = await this.Import(accountId, "06.01.2026;Main;Nákup – ABC GY – 1 kus;ABC GY;IE0000000001;1,0000;;50,0000;-50,00;EUR;;");
        var overdrawn = await this.Import(accountId, "07.01.2026;Main;Prodej – ABC GY – 2 kusy;ABC GY;IE0000000001;2,0000;;50,0000;100,00;EUR;;");

        using (Assert.EnterMultipleScope())
        {
            Assert.That(balanced.Outcome, Is.EqualTo(ImportOutcome.Succeeded));
            Assert.That(overdrawn.Outcome, Is.EqualTo(ImportOutcome.SucceededWithWarnings));
            Assert.That(overdrawn.Warnings, Has.Count.EqualTo(1));
        }
    }

    [Test]
    public async Task OnlyAnImportAddingTransactionsWakesThePriceDownload()
    {
        var accountId = await this.CreateAccount(Platform.Portu, "Classic");

        await this.Import(accountId, Deposit);

        var added = (await this.signal.Wait(TimeSpan.FromSeconds(1), TimeProvider.System, CancellationToken.None)).Any;

        await this.Import(accountId, Deposit);

        var known = (await this.signal.Wait(TimeSpan.FromMilliseconds(100), TimeProvider.System, CancellationToken.None)).Any;

        using (Assert.EnterMultipleScope())
        {
            Assert.That(added, Is.True, "an import with new transactions wakes the download");
            Assert.That(known, Is.False, "an import of known transactions does not");
        }
    }

    private static MemoryStream Stream(params string[] rows)
    {
        return new MemoryStream(Encoding.UTF8.GetBytes("﻿" + PortuCsv.Header + "\r\n" + string.Join("\r\n", rows) + "\r\n"));
    }

    [Test]
    public async Task AFileThatLacksStoredRowsOfItsDaysIsImportedOnlyWhenConfirmed()
    {
        var accountId = await this.CreateAccount(Platform.Portu, "Classic");
        const string buy = "06.01.2026;Main;Nákup – ABC LN – 2 kusy;ABC LN;IE0000000001;2,0000;;8,0000;-16,00;GBP;;";
        await this.Import(accountId, buy, Deposit);
        string[] renamed = [buy.Replace(";Main;", ";Other;", StringComparison.Ordinal), Deposit];

        var asked = await this.Service().ImportPortu(accountId, Stream(renamed), acceptMissing: false, CancellationToken.None);
        var confirmation = (PortuImportConfirmationItem)asked.Value;

        await using var context = TestDatabase.CreateContext(this.connectionString);
        var stored = (await context.Transactions.CountAsync(), await context.Portfolios.CountAsync(), await context.ImportRuns.CountAsync());
        var accepted = await this.Service().ImportPortu(accountId, Stream(renamed), acceptMissing: true, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That((confirmation.MissingRows, confirmation.NewRows), Is.EqualTo((1, 1)));
            Assert.That(
                confirmation.Missing,
                Is.EqualTo([new PortuMissingRowItem { Day = new DateOnly(2026, 1, 6), Kind = TransactionKind.Buy, Portfolio = "Main", Symbol = "ABC LN", Quantity = 2m, Amount = -16m, Currency = "GBP" }]));
            Assert.That(stored, Is.EqualTo((2, 1, 1)), "an unconfirmed file changes nothing");
            Assert.That(((PortuImportItem)accepted.Value).NewTransactions, Is.EqualTo(1));
        }
    }

    [Test]
    public async Task AFileOfOtherDaysLacksNothing()
    {
        var accountId = await this.CreateAccount(Platform.Portu, "Classic");
        await this.Import(accountId, Deposit);

        var item = await this.Import(accountId, Fee);

        Assert.That(item.NewTransactions, Is.EqualTo(1), "a stored day outside the file is not missing from it");
    }

    private PortuImportService Service()
    {
        var context = TestDatabase.CreateContext(this.connectionString);

        return new PortuImportService(
            context,
            new PostgresDistributedLock(context, TestUserContext.Default()),
            new PortuTransferPairing(context),
            new ImportRunRecorder(context, TestUserContext.Default(), this.signal, TimeProvider.System),
            TimeProvider.System,
            NullLogger<PortuImportService>.Instance);
    }

    private async Task<PortuImportItem> Import(Guid accountId, params string[] rows)
    {
        var result = await this.Service().ImportPortu(accountId, Stream(rows), acceptMissing: false, CancellationToken.None);

        return (PortuImportItem)result.Value;
    }

    private async Task<Guid> CreateAccount(Platform platform, string name)
    {
        await using var context = TestDatabase.CreateContext(this.connectionString);
        var account = new Account { Platform = platform, Name = name };

        context.Accounts.Add(account);
        await context.SaveChangesAsync();

        return account.Id;
    }
}
