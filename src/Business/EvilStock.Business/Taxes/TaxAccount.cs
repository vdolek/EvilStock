using EvilBrains.EvilStock.Domain.Investments;

namespace EvilBrains.EvilStock.Business.Taxes;

internal sealed record TaxAccount(Guid Id, string Name, Platform Platform);
