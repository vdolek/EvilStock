using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class ImportRunSourceIndex : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_ImportRuns_UserId_Source_Started_Id",
            table: "ImportRuns",
            columns: ["UserId", "Source", "Started", "Id"],
            descending: [false, false, true, true]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_ImportRuns_UserId_Source_Started_Id",
            table: "ImportRuns");
    }
}
