using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class TransactionTradeDetails : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<decimal>(
            name: "Fee",
            table: "Transactions",
            type: "numeric(38,18)",
            nullable: true,
            precision: 38,
            scale: 18);

        migrationBuilder.AddColumn<Guid>(
            name: "SubjectAssetId",
            table: "Transactions",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_SubjectAssetId",
            table: "Transactions",
            column: "SubjectAssetId");

        migrationBuilder.AddForeignKey(
            name: "FK_Transactions_Assets_SubjectAssetId",
            table: "Transactions",
            column: "SubjectAssetId",
            principalTable: "Assets",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Transactions_Assets_SubjectAssetId",
            table: "Transactions");

        migrationBuilder.DropIndex(
            name: "IX_Transactions_SubjectAssetId",
            table: "Transactions");

        migrationBuilder.DropColumn(
            name: "Fee",
            table: "Transactions");

        migrationBuilder.DropColumn(
            name: "SubjectAssetId",
            table: "Transactions");
    }
}
