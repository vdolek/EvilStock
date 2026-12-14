using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class WalletAddresses : Migration
{
    private static readonly string[] NetworkAddress = ["Network", "Address"];

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "WalletAddresses",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                Network = table.Column<int>(type: "integer", nullable: false),
                Address = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_WalletAddresses", static x => x.Id);
                table.ForeignKey(
                    name: "FK_WalletAddresses_Accounts_AccountId",
                    column: static x => x.AccountId,
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_WalletAddresses_AccountId",
            table: "WalletAddresses",
            column: "AccountId");

        migrationBuilder.CreateIndex(
            name: "IX_WalletAddresses_Network_Address",
            table: "WalletAddresses",
            columns: NetworkAddress,
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "WalletAddresses");
    }
}
