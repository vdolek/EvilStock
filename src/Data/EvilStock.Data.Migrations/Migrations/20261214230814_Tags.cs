using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class Tags : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Tags",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_Tags", static x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "PortfolioTags",
            columns: static table => new
            {
                TagId = table.Column<Guid>(type: "uuid", nullable: false),
                PortfolioId = table.Column<Guid>(type: "uuid", nullable: false),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_PortfolioTags", static x => new { x.TagId, x.PortfolioId });
                table.ForeignKey(
                    name: "FK_PortfolioTags_Portfolios_PortfolioId",
                    column: static x => x.PortfolioId,
                    principalTable: "Portfolios",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_PortfolioTags_Tags_TagId",
                    column: static x => x.TagId,
                    principalTable: "Tags",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_PortfolioTags_PortfolioId",
            table: "PortfolioTags",
            column: "PortfolioId");

        migrationBuilder.CreateIndex(
            name: "IX_Tags_Name",
            table: "Tags",
            column: "Name",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "PortfolioTags");

        migrationBuilder.DropTable(
            name: "Tags");
    }
}
