using EvilBrains.EvilStock.Api.Contract.Portu;

namespace EvilBrains.EvilStock.Business.Portu;

public readonly union PortuImportResult(PortuImportItem, PortuImportConfirmationItem, PortuImportFailure, PortuImportRejection);
