namespace EvilBrains.EvilStock.Domain.AnyCoin;

public static class AnyCoinPairing
{
    // AnyCoin takes the network fee from the coins it sends.
    private const decimal MaxFeeShare = 0.05m;

    /// <summary>
    /// Pairs the arrivals in order of their day with the purchase of the same coin from that day or earlier whose
    /// quantity is the arrival's or at most 5 % more, where only one purchase fits.
    /// </summary>
    public static AnyCoinPairs Pair(IReadOnlyList<AnyCoinPurchase> purchases, IReadOnlyList<AnyCoinArrival> arrivals)
    {
        var waiting = purchases
            .GroupBy(static purchase => purchase.Coin, StringComparer.Ordinal)
            .ToDictionary(static coin => coin.Key, static coin => coin.ToList(), StringComparer.Ordinal);
        var pairs = new List<AnyCoinPair>();
        var ambiguous = new List<AnyCoinArrival>();

        foreach (var arrival in arrivals.OrderBy(static arrival => arrival.Day).ThenBy(static arrival => arrival.TransactionId))
        {
            var coin = waiting.GetValueOrDefault(arrival.Coin, []);
            var candidates = coin.FindAll(purchase => purchase.Day <= arrival.Day
                && purchase.Quantity >= arrival.Quantity
                && purchase.Quantity <= arrival.Quantity * (1 + MaxFeeShare));

            if (candidates is [var purchase])
            {
                coin.Remove(purchase);
                pairs.Add(new AnyCoinPair(purchase.RawRecordId, arrival.TransactionId));
            }
            else if (candidates.Count > 1)
            {
                ambiguous.Add(arrival);
            }
        }

        return new AnyCoinPairs(pairs, ambiguous);
    }
}
