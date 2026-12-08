namespace EvilBrains.EvilStock.Business.Auth;

public enum PasswordChangeOutcome
{
    Changed = 0,

    WrongCurrentPassword = 1,

    LockedOut = 2,

    InvalidNewPassword = 3,
}
