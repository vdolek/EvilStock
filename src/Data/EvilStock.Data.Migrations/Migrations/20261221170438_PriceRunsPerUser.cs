using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class PriceRunsPerUser : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Every user gets a copy of each shared price run.
        migrationBuilder.Sql(
            """
            INSERT INTO "ImportRuns" ("Id", "UserId", "Source", "AccountId", "Started", "Finished", "Outcome", "NewRows", "Error", "Warnings", "Deleted")
            SELECT gen_random_uuid(), "Users"."Id", "Run"."Source", "Run"."AccountId", "Run"."Started", "Run"."Finished", "Run"."Outcome", "Run"."NewRows", "Run"."Error", "Run"."Warnings", "Run"."Deleted"
            FROM "ImportRuns" AS "Run"
            CROSS JOIN "Users"
            WHERE "Run"."UserId" IS NULL
            ORDER BY "Run"."Sequence", "Users"."Created", "Users"."Id";

            DELETE FROM "ImportRuns" WHERE "UserId" IS NULL;
            """);

        migrationBuilder.AlterColumn<Guid>(
            name: "UserId",
            table: "ImportRuns",
            type: "uuid",
            nullable: false,
            oldClrType: typeof(Guid),
            oldType: "uuid",
            oldNullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterColumn<Guid>(
            name: "UserId",
            table: "ImportRuns",
            type: "uuid",
            nullable: true,
            oldClrType: typeof(Guid),
            oldType: "uuid");
    }
}
