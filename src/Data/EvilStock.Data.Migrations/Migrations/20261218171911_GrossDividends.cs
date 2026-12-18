using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class GrossDividends : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "GrossAmount",
            table: "Transactions",
            type: "numeric(38,18)",
            nullable: true,
            precision: 38,
            scale: 18);

        migrationBuilder.AddColumn<Guid>(
            name: "GrossAssetId",
            table: "Transactions",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_GrossAssetId",
            table: "Transactions",
            column: "GrossAssetId");

        migrationBuilder.AddForeignKey(
            name: "FK_Transactions_Assets_GrossAssetId",
            table: "Transactions",
            column: "GrossAssetId",
            principalTable: "Assets",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Transactions_Assets_GrossAssetId",
            table: "Transactions");

        migrationBuilder.DropIndex(
            name: "IX_Transactions_GrossAssetId",
            table: "Transactions");

        migrationBuilder.DropColumn(
            name: "GrossAmount",
            table: "Transactions");

        migrationBuilder.DropColumn(
            name: "GrossAssetId",
            table: "Transactions");
    }
}
