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
              AND left(cash."DedupeKey", length(item."DedupeKey") + 6) = item."DedupeKey" || ':cash:';
            """);

        // A split gets a record in the latest download of its account that added transactions before it was stored.
        migrationBuilder.Sql("""
            WITH split AS (
                SELECT transaction."Id", transaction."DedupeKey", transaction."Day",
                    (SELECT run."Id"
                     FROM "ImportRuns" AS run
                     WHERE run."Source" = 4 AND run."AccountId" = portfolio."AccountId" AND run."NewRows" > 0
                       AND run."Started" <= transaction."Created"
                     ORDER BY run."Started" DESC
                     LIMIT 1) AS "ImportRunId"
                FROM "Transactions" AS transaction
                JOIN "Portfolios" AS portfolio ON portfolio."Id" = transaction."PortfolioId"
                JOIN "Accounts" AS account ON account."Id" = portfolio."AccountId"
                WHERE transaction."RawRecordId" IS NULL AND transaction."Kind" = 12 AND account."Platform" = 2
            ),
            record AS (
                INSERT INTO "RawRecords" ("Id", "ImportRunId", "Line", "Content")
                SELECT gen_random_uuid(), split."ImportRunId",
                    (SELECT coalesce(max(other."Line"), 0) FROM "RawRecords" AS other WHERE other."ImportRunId" = split."ImportRunId")
                        + row_number() OVER (PARTITION BY split."ImportRunId" ORDER BY split."Id"),
                    jsonb_build_object('TransactionId', split."Id", 'DedupeKey', split."DedupeKey", 'Day', split."Day")
                FROM split
                WHERE split."ImportRunId" IS NOT NULL
                RETURNING "Id", "Content"
            )
            UPDATE "Transactions" AS transaction
            SET "RawRecordId" = record."Id"
            FROM record
            WHERE transaction."Id" = (record."Content" ->> 'TransactionId')::uuid;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
