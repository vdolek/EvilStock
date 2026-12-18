using System.Diagnostics;
using EvilBrains.EvilStock.Api.Contract.Allocations;
using EvilBrains.EvilStock.Business.Investments;
using EvilBrains.EvilStock.Business.Tracing;
using EvilBrains.EvilStock.Data;
using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Business.Allocations;

internal sealed class AllocationService(ApplicationDbContext dbContext, TimeProvider clock) : IAllocationService
{
    public const string UntaggedKey = "untagged";

    public async Task<AllocationResult> GetAllocation(
        IReadOnlyList<Guid>? portfolioIds,
        IReadOnlyList<Guid>? tagIds,
        bool untagged,
        DateOnly? from,
        DateOnly? to,
        AllocationDimension by,
        CancellationToken token)
    {
        var today = PragueCalendar.Today(clock);
        var lastDay = to ?? today;

        if (InvestmentSelection.RangeFailure(from, lastDay, today) is { } failure)
            return failure;

        if ((tagIds is { Count: > 0 } || untagged) && portfolioIds is { Count: > 0 })
            return InvestmentHistoryFailure.MixedSelection;

        var (selection, tagGroups) = await InvestmentSelection.Resolve(dbContext, portfolioIds, tagIds, untagged, token);
        var portfolios = await this.ListPortfolios(selection, token);
        var inputs = await HistoryInputs.Load(dbContext, lastDay, token);

        if (by == AllocationDimension.Currency)
        {
            var currencies = Calculate(by, selection, () => Allocation.ByCurrencies(inputs.Assets, inputs.Prices, inputs.Transactions, selection, from, lastDay), static currencies => currencies.Allocation);

            return Item(currencies.Allocation, inputs, CurrencyPart) with { CurrencyEffect = Effect(currencies.Effect) };
        }

        if (by is AllocationDimension.Kind or AllocationDimension.Asset)
        {
            Func<HistoryAsset, string> key = by == AllocationDimension.Kind ? static asset => asset.Kind.ToString() : AssetKey.Of;
            var set = Calculate(by, selection, () => Allocation.ByAssets(inputs.Assets, inputs.Prices, inputs.Transactions, selection, key, from, lastDay), static set => set);

            return Item(set, inputs, part => AssetPart(by, part));
        }

        var groups = by == AllocationDimension.Tag
            ? await this.TagGroups(selection, tagGroups, tagIds is { Count: > 0 } || untagged, token)
            : PortfolioGroups(by, portfolios);
        var byKey = groups.ToDictionary(static group => group.Group.Key, StringComparer.Ordinal);
        List<AllocationGroup> allocationGroups = [.. groups.Select(static group => group.Group)];
        var calculated = Calculate(by, selection, () => Allocation.ByPortfolios(inputs.Assets, inputs.Prices, inputs.Transactions, selection, allocationGroups, from, lastDay), static set => set);

        return Item(calculated, inputs, part => byKey[part.Key].Item with { Value = Koruna(part.Value), Values = Values(part.Values) });
    }

    private static T Calculate<T>(AllocationDimension by, HashSet<Guid> selection, Func<T> calculate, Func<T, AllocationSet> setOf)
    {
        using var span = Spans.Source.StartActivity("Calculate allocation");

        span?.SetTag("by", by.ToString());
        span?.SetTag("portfolios", selection.Count);

        var calculated = calculate();
        var set = setOf(calculated);

        span?.SetTag("parts", set.Parts.Count);
        span?.SetTag("days", set.Days.Count);

        return calculated;
    }

    private static AllocationItem Item(AllocationSet set, HistoryInputs inputs, Func<AllocationPart, AllocationPartItem> part)
    {
        var symbols = inputs.Assets.ToDictionary(static asset => asset.Id, static asset => asset.Symbol);

        return new AllocationItem
        {
            From = set.From,
            To = set.To,
            FirstDay = set.FirstDay,
            Total = set.Totals.Count > 0 ? Koruna(set.Totals[^1]) : 0,
            Parts = [.. set.Parts.Select(part)],
            Days = set.Days,
            Totals = [.. set.Totals.Select(Koruna)],
            Other = Values(set.Other),
            AssetsWithoutPrice = [.. set.AssetsWithoutPrice.Select(assetId => symbols[assetId]).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal)],
        };
    }

    private static AllocationPartItem AssetPart(AllocationDimension by, AllocationPart part)
    {
        var asset = part.Asset!;

        return new AllocationPartItem
        {
            Key = part.Key,
            Kind = asset.Kind,
            Name = by == AllocationDimension.Asset ? asset.Name : null,
            Symbol = by == AllocationDimension.Asset ? asset.Symbol : null,
            Value = Koruna(part.Value),
            Values = Values(part.Values),
        };
    }

    private static AllocationPartItem CurrencyPart(AllocationPart part)
    {
        var crypto = string.Equals(part.Key, AssetCurrency.Crypto, StringComparison.Ordinal);

        return new AllocationPartItem
        {
            Key = part.Key,
            Kind = crypto ? AssetKind.Crypto : AssetKind.Currency,
            Name = crypto ? null : AssetNames.Display(AssetKind.Currency, part.Key, name: null),
            Symbol = crypto ? null : part.Key,
            Value = Koruna(part.Value),
            Values = Values(part.Values),
        };
    }

    /// <summary>
    /// The effect with each amount rounded; the price is what the rounded profit leaves.
    /// </summary>
    private static CurrencyEffectItem Effect(CurrencyEffect effect)
    {
        return new CurrencyEffectItem
        {
            Profit = Koruna(effect.Profit),
            Price = Koruna(effect.Profit) - Koruna(effect.Income) - Koruna(effect.Fx),
            Income = Koruna(effect.Income),
            Fx = Koruna(effect.Fx),
            FxDays = Values(effect.FxDays)!,
            Parts =
            [
                .. effect.Parts.Select(static part => new CurrencyEffectPartItem
                {
                    Key = part.Key,
                    AssetCount = part.AssetCount,
                    Cash = Koruna(part.Cash),
                    RateFrom = part.RateFrom,
                    RateTo = part.RateTo,
                    Profit = Koruna(part.Profit),
                    Price = Koruna(part.Profit) - Koruna(part.Income) - Koruna(part.Fx ?? 0),
                    Income = Koruna(part.Income),
                    Fx = part.Fx is { } fx ? Koruna(fx) : null,
                    FxDays = Values(part.FxDays),
                }),
            ],
        };
    }

    /// <summary>
    /// A part a platform, an account or a portfolio of the selection.
    /// </summary>
    private static List<GroupPart> PortfolioGroups(AllocationDimension by, List<SelectedPortfolio> portfolios)
    {
        return by switch
        {
            AllocationDimension.Platform =>
            [
                .. portfolios
                    .GroupBy(static portfolio => portfolio.Platform)
                    .Select(static platform => Group(
                        platform.Key.ToString(),
                        platform,
                        new AllocationPartItem { Key = platform.Key.ToString(), Platform = platform.Key, Value = 0 })),
            ],
            AllocationDimension.Account =>
            [
                .. portfolios
                    .GroupBy(static portfolio => portfolio.AccountId)
                    .Select(static account => Group(
                        account.Key.ToString(),
                        account,
                        new AllocationPartItem { Key = account.Key.ToString(), Platform = account.First().Platform, Account = account.First().Account, Value = 0 })),
            ],
            AllocationDimension.Portfolio =>
            [
                .. portfolios.Select(static portfolio => Group(
                    portfolio.Id.ToString(),
                    [portfolio],
                    new AllocationPartItem { Key = portfolio.Id.ToString(), Platform = portfolio.Platform, Account = portfolio.Account, Name = portfolio.Name, Value = 0 })),
            ],
            AllocationDimension.Kind or AllocationDimension.Currency or AllocationDimension.Tag or AllocationDimension.Asset => throw new UnreachableException(),
            _ => throw new UnreachableException(),
        };
    }

    private static GroupPart Group(string key, IEnumerable<SelectedPortfolio> portfolios, AllocationPartItem item)
    {
        List<Guid> portfolioIds = [.. portfolios.Select(static portfolio => portfolio.Id)];

        return new GroupPart(new AllocationGroup(key, portfolioIds.ToHashSet()), item with { PortfolioIds = portfolioIds });
    }

    /// <summary>
    /// The tag groups of a selection by tags; else each tag with a selected portfolio, by name, then the selected
    /// portfolios without a tag.
    /// </summary>
    private async Task<List<GroupPart>> TagGroups(HashSet<Guid> selection, List<TagGroup> tagGroups, bool byTags, CancellationToken token)
    {
        var groups = tagGroups;

        if (!byTags)
        {
            groups = await dbContext.Tags
                .Where(tag => dbContext.PortfolioTags.Any(portfolioTag => portfolioTag.TagId == tag.Id && selection.Contains(portfolioTag.PortfolioId)))
                .OrderBy(static tag => tag.Name)
                .Select(tag => new TagGroup(
                    tag.Id,
                    tag.Name,
                    tag.Portfolios
                        .Where(portfolioTag => selection.Contains(portfolioTag.PortfolioId))
                        .Select(static portfolioTag => portfolioTag.PortfolioId)
                        .ToList()))
                .ToListAsync(token);

            var tagged = await dbContext.PortfolioTags
                .Where(portfolioTag => selection.Contains(portfolioTag.PortfolioId))
                .Select(static portfolioTag => portfolioTag.PortfolioId)
                .ToHashSetAsync(token);

            groups.Add(new TagGroup(TagId: null, Name: null, [.. selection.Where(portfolioId => !tagged.Contains(portfolioId))]));
        }

        return
        [
            .. groups.Select(static group =>
            {
                var key = group.TagId?.ToString() ?? UntaggedKey;

                return new GroupPart(
                    new AllocationGroup(key, group.PortfolioIds.ToHashSet()),
                    new AllocationPartItem { Key = key, Name = group.Name, PortfolioIds = group.PortfolioIds, Value = 0 });
            }),
        ];
    }

    private async Task<List<SelectedPortfolio>> ListPortfolios(IReadOnlySet<Guid> selection, CancellationToken token)
    {
        return await dbContext.Portfolios
            .Where(portfolio => selection.Contains(portfolio.Id))
            .OrderBy(static portfolio => portfolio.Account!.Platform)
            .ThenBy(static portfolio => portfolio.Account!.Name)
            .ThenBy(static portfolio => portfolio.Name)
            .Select(static portfolio => new SelectedPortfolio(portfolio.Id, portfolio.Name, portfolio.AccountId, portfolio.Account!.Name, portfolio.Account.Platform))
            .ToListAsync(token);
    }

    private static List<decimal>? Values(IReadOnlyList<decimal>? values)
    {
        return values?.Select(Koruna).ToList();
    }

    private static decimal Koruna(decimal amount)
    {
        return Math.Round(amount, 2, MidpointRounding.AwayFromZero);
    }

    private sealed record SelectedPortfolio(Guid Id, string Name, Guid AccountId, string Account, Platform Platform);

    /// <summary>
    /// A group of portfolios and the part it answers as, its value still to fill.
    /// </summary>
    private sealed record GroupPart(AllocationGroup Group, AllocationPartItem Item);
}
