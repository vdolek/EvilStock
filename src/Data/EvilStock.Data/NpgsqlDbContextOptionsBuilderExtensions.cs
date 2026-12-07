using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;

namespace EvilBrains.EvilStock.Data;

public static class NpgsqlDbContextOptionsBuilderExtensions
{
    // Nothing references the migrations assembly at compile time, so it is loaded by name; the host
    // carries it into its output through a project reference.
    private const string MigrationsAssemblyName = "EvilBrains.EvilStock.Data.Migrations";

    private const string MigrationsHistoryTableName = "_MigrationsHistory";

    /// <summary>
    /// Runtime and design time configure this identically, or EF looks for the history in another table and re-applies every migration.
    /// </summary>
    public static NpgsqlDbContextOptionsBuilder UseEvilStockMigrations(this NpgsqlDbContextOptionsBuilder builder, string schema)
    {
        builder.MigrationsAssembly(MigrationsAssemblyName);
        builder.MigrationsHistoryTable(MigrationsHistoryTableName, schema);

        return builder;
    }
}
