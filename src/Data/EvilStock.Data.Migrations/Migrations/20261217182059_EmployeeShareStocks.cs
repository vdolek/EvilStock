using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class EmployeeShareStocks : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // An IBI account with entries would lose them; one without entries is deleted, its stock was fixed.
        migrationBuilder.Sql(
            """
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM "Portfolios" AS p JOIN "Accounts" AS a ON a."Id" = p."AccountId" WHERE a."Platform" = 5) THEN
                    RAISE EXCEPTION 'An IBI account holds entries; it has no stock to keep them under.';
                END IF;
            END
            $$;
            DELETE FROM "Accounts" WHERE "Platform" = 5;
            """);

        migrationBuilder.AddColumn<string>(
            name: "Exchange",
            table: "Assets",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "ShareAssetId",
            table: "Accounts",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Accounts_ShareAssetId",
            table: "Accounts",
            column: "ShareAssetId");

        migrationBuilder.AddForeignKey(
            name: "FK_Accounts_Assets_ShareAssetId",
            table: "Accounts",
            column: "ShareAssetId",
            principalTable: "Assets",
            principalColumn: "Id");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Accounts_Assets_ShareAssetId",
            table: "Accounts");

        migrationBuilder.DropIndex(
            name: "IX_Accounts_ShareAssetId",
            table: "Accounts");

        migrationBuilder.DropColumn(
            name: "Exchange",
            table: "Assets");

        migrationBuilder.DropColumn(
            name: "ShareAssetId",
            table: "Accounts");
    }
}
