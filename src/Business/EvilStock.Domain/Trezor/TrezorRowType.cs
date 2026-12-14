namespace EvilBrains.EvilStock.Domain.Trezor;

/// <summary>
/// The type of the whole transaction a row belongs to.
/// </summary>
public enum TrezorRowType
{
    Received = 1,

    Sent = 2,

    Self = 3,

    Contract = 4,

    Failed = 5,
}
