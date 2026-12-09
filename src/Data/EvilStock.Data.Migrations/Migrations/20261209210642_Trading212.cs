using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class Trading212 : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ExternalId",
            table: "Portfolios",
            type: "character varying(32)",
            maxLength: 32,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "Splits",
            columns: static table => new
            {
                AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                Ratio = table.Column<decimal>(type: "numeric(38,18)", nullable: false, precision: 38, scale: 18),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_Splits", static x => new { x.AssetId, x.Day });
                table.ForeignKey(
                    name: "FK_Splits_Assets_AssetId",
                    column: static x => x.AssetId,
                    principalTable: "Assets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Portfolios_AccountId_ExternalId",
            table: "Portfolios",
            columns: ["AccountId", "ExternalId"],
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Splits");

        migrationBuilder.DropIndex(
            name: "IX_Portfolios_AccountId_ExternalId",
            table: "Portfolios");

        migrationBuilder.DropColumn(
            name: "ExternalId",
            table: "Portfolios");
    }
}
