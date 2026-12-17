using EvilBrains.EvilStock.Api.Contract.Stocks;

namespace EvilBrains.EvilStock.Business.Stocks;

public readonly union StockResult(StockItem, StockFailure, StockRejection);
