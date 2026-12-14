using EvilBrains.EvilStock.Domain.Wallets.BnbSmartChain;

namespace EvilBrains.EvilStock.Business.Wallets.BnbSmartChain;

/// <summary>
/// A page of the transfers of an address, newest first, of at most <see cref="MaxCount"/>; <c>PageKey</c> names the next
/// page, none or empty on the last.
/// </summary>
internal sealed record NodeRealPage(IReadOnlyList<NodeRealTransfer> Transfers, string? PageKey = null)
{
    // The most transfers NodeReal lists on a page.
    public const int MaxCount = 1_000;
}
