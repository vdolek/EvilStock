namespace EvilBrains.EvilStock.Domain.Trezor;

/// <summary>
/// The type of the whole transaction a row belongs to.
/// </summary>
public enum TrezorRowType
{
    Received,

    Sent,

    Self,

    Contract,

    Failed,
}
