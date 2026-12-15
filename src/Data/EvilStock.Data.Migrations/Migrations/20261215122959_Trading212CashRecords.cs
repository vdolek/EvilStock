using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class Trading212CashRecords : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // A cash move of a Pie shares the raw record of the item it comes from, so deleting the run takes it back.
        migrationBuilder.Sql("""
            UPDATE "Transactions" AS cash
            SET "RawRecordId" = item."RawRecordId"
            FROM "Transactions" AS item, "Portfolios" AS cash_portfolio, "Portfolios" AS item_portfolio, "Accounts" AS account
            WHERE cash."RawRecordId" IS NULL
              AND item."RawRecordId" IS NOT NULL
              AND cash."PortfolioId" = cash_portfolio."Id"
              AND item."PortfolioId" = item_portfolio."Id"
              AND cash_portfolio."AccountId" = account."Id"
              AND item_portfolio."AccountId" = account."Id"
              AND account."Platform" = 2
              AND left(cash."DedupeKey", length(item."DedupeKey") + 6) = item."DedupeKey" || ':cash:'
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
