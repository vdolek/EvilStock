using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class EmployeeShareStocks : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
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

        // An IBI account with entries held them in the SMWB stock; one without entries has no stock and goes.
        migrationBuilder.Sql(
            """
            UPDATE "Accounts" AS a SET "ShareAssetId" = s."Id"
            FROM "Assets" AS s
            WHERE a."Platform" = 5 AND s."Kind" = 3 AND s."Symbol" = 'SMWB'
                AND EXISTS (SELECT 1 FROM "Portfolios" AS p WHERE p."AccountId" = a."Id");
            DELETE FROM "Accounts" AS a WHERE a."Platform" = 5 AND a."ShareAssetId" IS NULL
                AND NOT EXISTS (SELECT 1 FROM "Portfolios" AS p WHERE p."AccountId" = a."Id");
            """);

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
