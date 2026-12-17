namespace EvilBrains.EvilStock.Business.Auth;

public enum PasswordChangeOutcome
{
    Changed,

    WrongCurrentPassword,

    LockedOut,

    InvalidNewPassword,
}
