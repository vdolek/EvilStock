using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class Trading212CashPortfolioName : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE "Portfolios" AS portfolio
            SET "Name" = 'Hotovost'
            FROM "Accounts" AS account
            WHERE portfolio."AccountId" = account."Id"
              AND account."Platform" = 'Trading212'
              AND portfolio."ExternalId" IS NULL
              AND portfolio."Name" = 'Mimo Pies'
              AND NOT EXISTS (SELECT 1 FROM "Portfolios" AS other WHERE other."AccountId" = account."Id" AND other."Name" = 'Hotovost')
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
