using EvilBrains.EvilStock.Api.Contract.Greetings;

namespace EvilBrains.EvilStock.Business.Greetings;

public readonly union GreetingCreateResult(GreetingItem, GreetingCreateFailure);
