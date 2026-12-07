namespace EvilBrains.EvilStock.Data;

public interface IDatabaseMigrator
{
    public Task Migrate(CancellationToken token);
}
