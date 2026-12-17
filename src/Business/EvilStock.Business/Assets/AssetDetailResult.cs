using EvilBrains.EvilStock.Api.Contract.Assets;
using EvilBrains.EvilStock.Business.Investments;

namespace EvilBrains.EvilStock.Business.Assets;

public readonly union AssetDetailResult(AssetDetailItem, InvestmentHistoryFailure, AssetDetailFailure);
