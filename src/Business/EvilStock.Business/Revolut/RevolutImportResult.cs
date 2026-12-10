using EvilBrains.EvilStock.Api.Contract.Revolut;

namespace EvilBrains.EvilStock.Business.Revolut;

public readonly union RevolutImportResult(RevolutImportItem, RevolutImportFailure, RevolutImportRejection);
