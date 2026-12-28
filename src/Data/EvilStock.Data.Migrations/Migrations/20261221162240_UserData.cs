using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class UserData : Migration
{
    private static readonly string[] UserTables =
        ["Accounts", "Portfolios", "Transactions", "Entries", "RawRecords", "WalletAddresses", "ShareTaxYears", "Tags", "PortfolioTags", "SourceKeys"];

    private static readonly string[] KeyedTables = ["Accounts", "Portfolios", "Transactions", "Tags"];

    private static readonly UserReference[] References =
    [
        new("Portfolios", "Accounts", "AccountId", Index: false),
        new("WalletAddresses", "Accounts", "AccountId", Index: true),
        new("ShareTaxYears", "Accounts", "AccountId", Index: false),
        new("Transactions", "Portfolios", "PortfolioId", Index: false),
        new("Entries", "Transactions", "TransactionId", Index: true),
        new("PortfolioTags", "Portfolios", "PortfolioId", Index: true),
        new("PortfolioTags", "Tags", "TagId", Index: false),
    ];

    private static readonly UniqueIndex[] UniqueIndexes =
    [
        new("Accounts", ["Platform", "Name"]),
        new("Tags", ["Name"]),
        new("WalletAddresses", ["Network", "Address"]),
    ];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        foreach (var reference in References)
        {
            migrationBuilder.DropForeignKey($"FK_{reference.Table}_{reference.Principal}_{reference.Column}", reference.Table);

            if (reference.Index)
                migrationBuilder.DropIndex($"IX_{reference.Table}_{reference.Column}", reference.Table);
        }

        foreach (var index in UniqueIndexes)
            migrationBuilder.DropIndex($"IX_{index.Table}_{string.Join('_', index.Columns)}", index.Table);

        migrationBuilder.DropPrimaryKey("PK_SourceKeys", "SourceKeys");

        foreach (var table in UserTables.Append("ImportRuns"))
            migrationBuilder.AddColumn<Guid>("UserId", table, "uuid", nullable: true);

        // The data so far belongs to the first user; a price download's run belongs to nobody.
        foreach (var table in UserTables)
            migrationBuilder.Sql($"""UPDATE "{table}" SET "UserId" = (SELECT "Id" FROM "Users" ORDER BY "Created", "Id" LIMIT 1);""");

        migrationBuilder.Sql("""UPDATE "ImportRuns" SET "UserId" = (SELECT "Id" FROM "Users" ORDER BY "Created", "Id" LIMIT 1) WHERE "Source"::text NOT IN ('Cnb', 'Csu', 'Yahoo');""");

        foreach (var table in UserTables)
            migrationBuilder.AlterColumn<Guid>("UserId", table, "uuid", nullable: false, oldClrType: typeof(Guid), oldType: "uuid", oldNullable: true);

        AddKeys(migrationBuilder);
        AddReferences(migrationBuilder);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        foreach (var table in UserTables.Append("ImportRuns"))
            migrationBuilder.DropForeignKey($"FK_{table}_Users_UserId", table);

        foreach (var reference in References)
            migrationBuilder.DropForeignKey($"FK_{reference.Table}_{reference.Principal}_UserId_{reference.Column}", reference.Table);

        migrationBuilder.DropPrimaryKey("PK_SourceKeys", "SourceKeys");

        foreach (var table in KeyedTables)
            migrationBuilder.DropUniqueConstraint($"AK_{table}_UserId_Id", table);

        // Dropping the column drops every index on it.
        foreach (var table in UserTables.Append("ImportRuns"))
            migrationBuilder.DropColumn("UserId", table);

        migrationBuilder.AddPrimaryKey("PK_SourceKeys", "SourceKeys", "Source");

        foreach (var index in UniqueIndexes)
            migrationBuilder.CreateIndex($"IX_{index.Table}_{string.Join('_', index.Columns)}", index.Table, index.Columns, unique: true);

        foreach (var reference in References)
        {
            if (reference.Index)
                migrationBuilder.CreateIndex($"IX_{reference.Table}_{reference.Column}", reference.Table, reference.Column);

            migrationBuilder.AddForeignKey(
                $"FK_{reference.Table}_{reference.Principal}_{reference.Column}",
                reference.Table,
                reference.Column,
                reference.Principal,
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }

    private static void AddKeys(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddPrimaryKey("PK_SourceKeys", "SourceKeys", ["UserId", "Source"]);

        foreach (var table in KeyedTables)
            migrationBuilder.AddUniqueConstraint($"AK_{table}_UserId_Id", table, ["UserId", "Id"]);

        foreach (var index in UniqueIndexes)
            migrationBuilder.CreateIndex($"IX_{index.Table}_UserId_{string.Join('_', index.Columns)}", index.Table, ["UserId", .. index.Columns], unique: true);

        migrationBuilder.CreateIndex("IX_RawRecords_UserId", "RawRecords", "UserId");
        migrationBuilder.CreateIndex("IX_ImportRuns_UserId", "ImportRuns", "UserId");
    }

    private static void AddReferences(MigrationBuilder migrationBuilder)
    {
        foreach (var table in UserTables.Append("ImportRuns"))
        {
            migrationBuilder.AddForeignKey(
                $"FK_{table}_Users_UserId",
                table,
                "UserId",
                "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        foreach (var reference in References)
        {
            migrationBuilder.CreateIndex($"IX_{reference.Table}_UserId_{reference.Column}", reference.Table, ["UserId", reference.Column]);
            migrationBuilder.AddForeignKey(
                $"FK_{reference.Table}_{reference.Principal}_UserId_{reference.Column}",
                reference.Table,
                ["UserId", reference.Column],
                reference.Principal,
                principalColumns: ["UserId", "Id"],
                onDelete: ReferentialAction.Cascade);
        }
    }

    private sealed record UserReference(string Table, string Principal, string Column, bool Index);

    private sealed record UniqueIndex(string Table, string[] Columns);
}
