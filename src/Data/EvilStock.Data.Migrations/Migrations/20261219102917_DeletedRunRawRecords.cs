using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class DeletedRunRawRecords : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""DELETE FROM "RawRecords" WHERE "ImportRunId" IN (SELECT "Id" FROM "ImportRuns" WHERE "Deleted" IS NOT NULL);""");
    }

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
