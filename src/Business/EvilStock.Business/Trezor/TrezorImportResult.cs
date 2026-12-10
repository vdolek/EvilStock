using EvilBrains.EvilStock.Api.Contract.Trezor;

namespace EvilBrains.EvilStock.Business.Trezor;

public readonly union TrezorImportResult(TrezorImportItem, TrezorImportFailure, TrezorImportRejection);
