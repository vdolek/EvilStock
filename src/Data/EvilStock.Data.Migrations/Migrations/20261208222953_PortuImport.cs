using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class PortuImport : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        AddImportRunAccounts(migrationBuilder);
        CreateRawRecords(migrationBuilder);
        AddTransactionRawRecords(migrationBuilder);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Transactions_RawRecords_RawRecordId",
            table: "Transactions");

        migrationBuilder.DropIndex(
            name: "IX_Transactions_RawRecordId",
            table: "Transactions");

        migrationBuilder.DropColumn(
            name: "RawRecordId",
            table: "Transactions");

        migrationBuilder.DropTable(
            name: "RawRecords");

        migrationBuilder.DropForeignKey(
            name: "FK_ImportRuns_Accounts_AccountId",
            table: "ImportRuns");

        migrationBuilder.DropIndex(
            name: "IX_ImportRuns_AccountId",
            table: "ImportRuns");

        migrationBuilder.DropColumn(
            name: "AccountId",
            table: "ImportRuns");
    }

    private static void AddImportRunAccounts(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "AccountId",
            table: "ImportRuns",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_ImportRuns_AccountId",
            table: "ImportRuns",
            column: "AccountId");

        migrationBuilder.AddForeignKey(
            name: "FK_ImportRuns_Accounts_AccountId",
            table: "ImportRuns",
            column: "AccountId",
            principalTable: "Accounts",
            principalColumn: "Id");
    }

    private static void CreateRawRecords(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "RawRecords",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                ImportRunId = table.Column<Guid>(type: "uuid", nullable: false),
                Line = table.Column<int>(type: "integer", nullable: false),
                Content = table.Column<string>(type: "jsonb", nullable: false),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_RawRecords", static x => x.Id);
                table.ForeignKey(
                    name: "FK_RawRecords_ImportRuns_ImportRunId",
                    column: static x => x.ImportRunId,
                    principalTable: "ImportRuns",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_RawRecords_ImportRunId",
            table: "RawRecords",
            column: "ImportRunId");
    }

    private static void AddTransactionRawRecords(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "RawRecordId",
            table: "Transactions",
            type: "uuid",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_RawRecordId",
            table: "Transactions",
            column: "RawRecordId");

        migrationBuilder.AddForeignKey(
            name: "FK_Transactions_RawRecords_RawRecordId",
            table: "Transactions",
            column: "RawRecordId",
            principalTable: "RawRecords",
            principalColumn: "Id");
    }
}
