using EvilBrains.EvilStock.Api.Contract.Assets;
using EvilBrains.EvilStock.Business.Investments;

namespace EvilBrains.EvilStock.Business.Assets;

public readonly union AssetHoldingsResult(AssetHoldingsItem, InvestmentHistoryFailure);
