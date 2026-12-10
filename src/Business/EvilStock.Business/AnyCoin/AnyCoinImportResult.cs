using EvilBrains.EvilStock.Api.Contract.AnyCoin;

namespace EvilBrains.EvilStock.Business.AnyCoin;

public readonly union AnyCoinImportResult(AnyCoinImportItem, AnyCoinImportFailure, AnyCoinImportRejection);
