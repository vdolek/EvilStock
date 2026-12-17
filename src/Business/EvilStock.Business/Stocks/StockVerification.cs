namespace EvilBrains.EvilStock.Business.Stocks;

internal readonly union StockVerification(VerifiedStock, StockFailure, StockRejection);
