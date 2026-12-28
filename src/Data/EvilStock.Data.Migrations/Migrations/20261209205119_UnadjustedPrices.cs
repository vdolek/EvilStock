using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class UnadjustedPrices : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Stored Yahoo closes may be adjusted for later splits; the next download fetches them whole and unadjusted.
        migrationBuilder.Sql("""DELETE FROM "Prices" WHERE "AssetId" IN (SELECT "Id" FROM "Assets" WHERE "PriceSource" = 2);""");
    }

    protected override void Down(MigrationBuilder migrationBuilder) { }
}
