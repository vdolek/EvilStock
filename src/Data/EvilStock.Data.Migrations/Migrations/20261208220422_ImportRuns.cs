using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class ImportRuns : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ImportRuns",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Source = table.Column<int>(type: "integer", nullable: false),
                AccountId = table.Column<Guid>(type: "uuid", nullable: true),
                Started = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Finished = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Outcome = table.Column<int>(type: "integer", nullable: false),
                NewRows = table.Column<int>(type: "integer", nullable: false),
                Error = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                Warnings = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: true),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_ImportRuns", static x => x.Id);
                table.ForeignKey(
                    name: "FK_ImportRuns_Accounts_AccountId",
                    column: static x => x.AccountId,
                    principalTable: "Accounts",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_ImportRuns_AccountId",
            table: "ImportRuns",
            column: "AccountId");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ImportRuns");
    }
}
