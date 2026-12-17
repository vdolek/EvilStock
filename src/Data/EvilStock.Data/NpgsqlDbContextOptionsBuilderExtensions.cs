using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using Npgsql.NameTranslation;

namespace EvilBrains.EvilStock.Data;

public static class NpgsqlDbContextOptionsBuilderExtensions
{
    // Nothing references the migrations assembly at compile time, so it is loaded by name; the host
    // carries it into its output through a project reference.
    private const string MigrationsAssemblyName = "EvilBrains.EvilStock.Data.Migrations";

    private const string MigrationsHistoryTableName = "_MigrationsHistory";

    // EF compares the mapping by reference; a new translator per context builds a service provider per context.
    private static readonly NpgsqlNullNameTranslator KeepNames = new();

    /// <summary>
    /// Runtime and design time configure this identically, or EF looks for the history in another table and re-applies every migration,
    /// and reads and writes an enum column it does not know as a number.
    /// </summary>
    public static NpgsqlDbContextOptionsBuilder UseEvilStockMigrations(this NpgsqlDbContextOptionsBuilder builder)
    {
        builder.MigrationsAssembly(MigrationsAssemblyName);
        builder.MigrationsHistoryTable(MigrationsHistoryTableName);

        foreach (var type in DatabaseEnums.Types)
            builder.MapEnum(type, type.Name, nameTranslator: KeepNames);

        return builder;
    }
}
