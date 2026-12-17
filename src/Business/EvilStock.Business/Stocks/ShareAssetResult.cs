using EvilBrains.EvilStock.Data.Entities;

namespace EvilBrains.EvilStock.Business.Stocks;

public readonly union ShareAssetResult(Asset, StockFailure, StockRejection);
