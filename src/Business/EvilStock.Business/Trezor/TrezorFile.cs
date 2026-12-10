namespace EvilBrains.EvilStock.Business.Trezor;

/// <summary>
/// An uploaded export of one account from Trezor Suite.
/// </summary>
public sealed record TrezorFile(string Name, Stream Content);
