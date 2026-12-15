using EvilBrains.EvilStock.Data;
using Microsoft.EntityFrameworkCore;

namespace EvilBrains.EvilStock.Tests.Data;

/// <summary>
/// Creates the contexts a service opens beside its scoped one, on the test database.
/// </summary>
internal sealed class TestContextFactory(string connectionString) : IDbContextFactory<ApplicationDbContext>
{
    public ApplicationDbContext CreateDbContext()
    {
        return TestDatabase.CreateContext(connectionString);
    }
}
