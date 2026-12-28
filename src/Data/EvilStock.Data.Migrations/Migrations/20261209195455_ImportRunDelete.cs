using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class ImportRunDelete : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "Deleted",
            table: "ImportRuns",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<long>(
            name: "Sequence",
            table: "ImportRuns",
            type: "bigint",
            nullable: false)
            .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn);

        // Existing runs take their order from their start. The idempotent script runs this inside a DO block, where a bare SELECT fails.
        migrationBuilder.Sql(
            """
            UPDATE "ImportRuns" AS run SET "Sequence" = ordered.position
            FROM (SELECT "Id", row_number() OVER (ORDER BY "Started", "Id") AS position FROM "ImportRuns") AS ordered
            WHERE run."Id" = ordered."Id";
            DO $$ BEGIN
                PERFORM setval(pg_get_serial_sequence('"ImportRuns"', 'Sequence'), COALESCE(MAX("Sequence"), 0) + 1, false) FROM "ImportRuns";
            END $$;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "Deleted",
            table: "ImportRuns");

        migrationBuilder.DropColumn(
            name: "Sequence",
            table: "ImportRuns");
    }
}
