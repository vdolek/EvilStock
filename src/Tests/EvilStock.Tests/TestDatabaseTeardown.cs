using EvilBrains.EvilStock.Tests.Data;

namespace EvilBrains.EvilStock.Tests;

/// <summary>
/// NUnit instantiates it by concrete type.
/// </summary>
[SetUpFixture]
public sealed class TestDatabaseTeardown
{
    [OneTimeTearDown]
    public async Task RemoveDatabase()
    {
        await TestDatabase.Remove();
    }
}
