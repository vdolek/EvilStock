using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Domain.Taxes;

/// <summary>
/// The sales and exchanges of a year in CZK with the limit, the holding test and its cap applied.
/// </summary>
internal sealed class TaxSales(TaxReportInput input, TaxConverter converter, decimal taxRate)
{
    // § 4 odst. 1 písm. t) and zj) ZDP.
    private const decimal Limit = 100_000;

    // § 4 odst. 3 ZDP; for securities only in 2025.
    private const decimal TestCap = 40_000_000;

    private const int SecuritiesCapYear = 2025;

    private const int FirstCryptoLimitYear = 2025;

    private const int HeldYears = 3;

    private static readonly DateOnly CryptoTestFrom = new(2025, 2, 15);

    private readonly Dictionary<Guid, HistoryAsset> assets = input.Assets.ToDictionary(static asset => asset.Id);

    public TaxSection Section(TaxCategory category)
    {
        var drafts = input.Lots.Disposals
            .Where(disposal => disposal.Day.Year == input.Year && disposal.Kind != TaxDisposalKind.Outflow && this.Category(disposal.AssetId) == category)
            .Select(this.Draft)
            .ToList();

        var limitIncome = drafts
            .Where(static draft => draft.Counted)
            .Sum(static draft => draft.Income);
        decimal? limit = category == TaxCategory.Securities || input.Year >= FirstCryptoLimitYear ? Limit : null;
        var withinLimit = limitIncome <= limit;

        // The part of the income the holding test exempts above the cap is taxed, sale by sale in proportion.
        var testExempt = withinLimit ? 0 : drafts.Sum(static draft => draft.Income * draft.ExemptShare);
        var capped = (category == TaxCategory.Crypto || input.Year == SecuritiesCapYear) && testExempt > TestCap;
        var taxedShare = capped ? (testExempt - TestCap) / testExempt : 0;

        var sales = drafts.ConvertAll(draft => Sale(draft, withinLimit && draft.Counted, taxedShare));
        var taxableIncome = sales.Sum(static sale => sale.TaxableIncome);
        var expenses = sales.Sum(static sale => sale.TaxableExpenses);
        var claimable = Math.Min(expenses, taxableIncome);
        var taxBase = taxableIncome - claimable;

        return new TaxSection(
            category,
            sales.Sum(static sale => sale.Income),
            limitIncome,
            limit,
            withinLimit,
            sales.Sum(static sale => sale.ExemptIncome),
            taxableIncome,
            expenses,
            claimable,
            expenses - claimable,
            taxBase,
            taxBase * taxRate,
            sales);
    }

    private static TaxSale Sale(SaleDraft draft, bool limitExempt, decimal taxedShare)
    {
        var disposal = draft.Disposal;
        decimal exemptIncome;
        decimal taxableExpenses;
        TaxSaleStatus status;

        if (limitExempt)
        {
            exemptIncome = draft.Income;
            taxableExpenses = 0;
            status = TaxSaleStatus.ExemptLimit;
        }
        else
        {
            var exemptShare = draft.ExemptShare * (1 - taxedShare);

            exemptIncome = draft.Income * exemptShare;
            taxableExpenses = draft.TaxableCost + (draft.ExemptCost * taxedShare) + (draft.Fee * (1 - exemptShare));
            status = Status(draft.ExemptShare, draft.Income - exemptIncome - taxableExpenses);
        }

        return new TaxSale(
            disposal.TransactionId,
            disposal.AccountId,
            disposal.PortfolioId,
            disposal.AssetId,
            disposal.Day,
            disposal.Kind,
            disposal.Quantity,
            draft.Income,
            draft.TaxableCost + draft.ExemptCost,
            draft.Fee,
            exemptIncome,
            draft.Income - exemptIncome,
            taxableExpenses,
            status,
            draft.Lots);
    }

    private static TaxSaleStatus Status(decimal exemptShare, decimal result)
    {
        if (exemptShare == 1)
            return TaxSaleStatus.ExemptTest;

        if (exemptShare > 0)
            return TaxSaleStatus.PartlyExempt;

        return result < 0 ? TaxSaleStatus.LossOffset : TaxSaleStatus.Taxable;
    }

    private SaleDraft Draft(TaxDisposal disposal)
    {
        var emoney = this.assets[disposal.AssetId].Kind == AssetKind.Crypto && EmoneyTokens.Contains(this.assets[disposal.AssetId].Symbol);

        // Crypto has no exemption before 15 February 2025.
        var exemptible = this.assets[disposal.AssetId].Kind != AssetKind.Crypto || disposal.Day >= CryptoTestFrom;

        // An e-money token stays outside the limit (§ 4 odst. 1 písm. zj) ZDP); the holding test applies to it too.
        var counted = exemptible && !emoney;

        var lots = disposal.Lots.Select(lot => this.SaleLot(lot, disposal.Day, exemptible)).ToList();

        var quantity = lots.Sum(static lot => lot.Quantity);
        var exemptQuantity = lots
            .Where(static lot => lot.Exempt)
            .Sum(static lot => lot.Quantity);

        return new SaleDraft(
            disposal,
            disposal.Income is null ? 0 : converter.Czk(disposal.Income, disposal.Day),
            disposal.Fee is null ? 0 : converter.Czk(disposal.Fee, disposal.Day),
            lots,
            counted,
            quantity == 0 ? 0 : exemptQuantity / quantity,
            lots
                .Where(static lot => lot.Exempt)
                .Sum(static lot => lot.Cost ?? 0),
            lots
                .Where(static lot => !lot.Exempt)
                .Sum(static lot => lot.Cost ?? 0));
    }

    private TaxSaleLot SaleLot(TaxLot lot, DateOnly sold, bool exemptible)
    {
        var grant = input.GrantRate(lot);
        decimal? cost = lot.Cost is null ? null : converter.CzkOrNone(lot.Cost, lot.Acquired, grant?.Kind) ?? 0;

        int? unchosen = grant is { Chosen: false } ? lot.Acquired.Year : null;

        return new TaxSaleLot(lot.Acquired, lot.Quantity, cost, sold.DayNumber - lot.Acquired.DayNumber, exemptible && sold > lot.Acquired.AddYears(HeldYears)) { UnchosenGrantYear = unchosen };
    }

    private TaxCategory Category(Guid assetId)
    {
        return this.assets[assetId].Kind == AssetKind.Crypto ? TaxCategory.Crypto : TaxCategory.Securities;
    }

    /// <summary>
    /// A sale in CZK before the limit: its income with the fee, the fee, the lots, whether it counts towards the limit, the
    /// share of pieces from lots that passed the test, and the cost of those lots and of the rest.
    /// </summary>
    private sealed record SaleDraft(
        TaxDisposal Disposal,
        decimal Income,
        decimal Fee,
        List<TaxSaleLot> Lots,
        bool Counted,
        decimal ExemptShare,
        decimal ExemptCost,
        decimal TaxableCost);
}
