using EvilBrains.EvilStock.Domain.Benchmarks;
using EvilBrains.EvilStock.Domain.Investments;
using EvilBrains.EvilStock.Domain.SourceKeys;
using EvilBrains.EvilStock.Domain.Taxes;
using EvilBrains.EvilStock.Domain.Wallets;

namespace EvilBrains.EvilStock.Data;

/// <summary>
/// The enums stored as PostgreSQL enum types of their own name and value names.
/// </summary>
internal static class DatabaseEnums
{
    public static IReadOnlyList<Type> Types { get; } =
    [
        typeof(AssetKind),
        typeof(Benchmark),
        typeof(CorporateEventKind),
        typeof(DataSource),
        typeof(ImportOutcome),
        typeof(KeySource),
        typeof(Platform),
        typeof(PriceSource),
        typeof(ShareTaxMethod),
        typeof(TaxRateKind),
        typeof(TransactionKind),
        typeof(WalletNetwork),
    ];
}
