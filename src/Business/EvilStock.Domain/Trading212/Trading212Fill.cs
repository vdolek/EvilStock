namespace EvilBrains.EvilStock.Domain.Trading212;

public sealed record Trading212Fill(long Id, DateTimeOffset FilledAt, decimal Quantity, string Type, Trading212WalletImpact WalletImpact);
