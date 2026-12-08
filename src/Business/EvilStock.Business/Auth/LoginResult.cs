namespace EvilBrains.EvilStock.Business.Auth;

public readonly union LoginResult(AuthSession, LoginFailure);
