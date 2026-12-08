using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class InvestmentTracking : Migration
{
    private static readonly Guid CzkId = new(0x019b0000, 0x0000, 0x7000, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x01);

    private static readonly Guid EurId = new(0x019b0000, 0x0000, 0x7000, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x02);

    private static readonly Guid UsdId = new(0x019b0000, 0x0000, 0x7000, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x03);

    protected override void Up(MigrationBuilder migrationBuilder)
    {
        CreateAccounts(migrationBuilder);
        CreatePortfolios(migrationBuilder);
        CreateAssets(migrationBuilder);
        CreatePrices(migrationBuilder);
        CreateTransactions(migrationBuilder);
        CreateEntries(migrationBuilder);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Entries");

        migrationBuilder.DropTable(
            name: "Prices");

        migrationBuilder.DropTable(
            name: "Transactions");

        migrationBuilder.DropTable(
            name: "Assets");

        migrationBuilder.DropTable(
            name: "Portfolios");

        migrationBuilder.DropTable(
            name: "Accounts");
    }

    private static void CreateAccounts(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Accounts",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Platform = table.Column<int>(type: "integer", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_Accounts", static x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Accounts_Platform_Name",
            table: "Accounts",
            columns: ["Platform", "Name"],
            unique: true);
    }

    private static void CreatePortfolios(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Portfolios",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_Portfolios", static x => x.Id);
                table.ForeignKey(
                    name: "FK_Portfolios_Accounts_AccountId",
                    column: static x => x.AccountId,
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Portfolios_AccountId_Name",
            table: "Portfolios",
            columns: ["AccountId", "Name"],
            unique: true);
    }

    private static void CreateAssets(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Assets",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Kind = table.Column<int>(type: "integer", nullable: false),
                Symbol = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                Isin = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: true),
                QuoteAssetId = table.Column<Guid>(type: "uuid", nullable: true),
                PriceSource = table.Column<int>(type: "integer", nullable: false),
                PriceSymbol = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_Assets", static x => x.Id);
                table.ForeignKey(
                    name: "FK_Assets_Assets_QuoteAssetId",
                    column: static x => x.QuoteAssetId,
                    principalTable: "Assets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Assets_Kind_Symbol",
            table: "Assets",
            columns: ["Kind", "Symbol"],
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Assets_QuoteAssetId",
            table: "Assets",
            column: "QuoteAssetId");

        // CZK, EUR and USD; the koruna has no quote, the other two are priced in it by the ČNB.
        migrationBuilder.InsertData(
            table: "Assets",
            columns: ["Id", "Isin", "Kind", "PriceSource", "PriceSymbol", "QuoteAssetId", "Symbol"],
            values: new object[,]
            {
                { CzkId, null, 1, 0, null, null, "CZK" },
                { EurId, null, 1, 1, "EUR", CzkId, "EUR" },
                { UsdId, null, 1, 1, "USD", CzkId, "USD" },
            });
    }

    private static void CreatePrices(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Prices",
            columns: static table => new
            {
                AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                Close = table.Column<decimal>(type: "numeric(38,18)", nullable: false, precision: 38, scale: 18),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_Prices", static x => new { x.AssetId, x.Day });
                table.ForeignKey(
                    name: "FK_Prices_Assets_AssetId",
                    column: static x => x.AssetId,
                    principalTable: "Assets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });
    }

    private static void CreateTransactions(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Transactions",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                PortfolioId = table.Column<Guid>(type: "uuid", nullable: false),
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                Kind = table.Column<int>(type: "integer", nullable: false),
                Note = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                DedupeKey = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: true),
                TransferOutTransactionId = table.Column<Guid>(type: "uuid", nullable: true),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_Transactions", static x => x.Id);
                table.ForeignKey(
                    name: "FK_Transactions_Portfolios_PortfolioId",
                    column: static x => x.PortfolioId,
                    principalTable: "Portfolios",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_Transactions_Transactions_TransferOutTransactionId",
                    column: static x => x.TransferOutTransactionId,
                    principalTable: "Transactions",
                    principalColumn: "Id");
            });

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_PortfolioId_DedupeKey",
            table: "Transactions",
            columns: ["PortfolioId", "DedupeKey"],
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_TransferOutTransactionId",
            table: "Transactions",
            column: "TransferOutTransactionId",
            unique: true);
    }

    private static void CreateEntries(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Entries",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                TransactionId = table.Column<Guid>(type: "uuid", nullable: false),
                AssetId = table.Column<Guid>(type: "uuid", nullable: false),
                Quantity = table.Column<decimal>(type: "numeric(38,18)", nullable: false, precision: 38, scale: 18),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_Entries", static x => x.Id);
                table.ForeignKey(
                    name: "FK_Entries_Assets_AssetId",
                    column: static x => x.AssetId,
                    principalTable: "Assets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_Entries_Transactions_TransactionId",
                    column: static x => x.TransactionId,
                    principalTable: "Transactions",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Entries_AssetId",
            table: "Entries",
            column: "AssetId");

        migrationBuilder.CreateIndex(
            name: "IX_Entries_TransactionId",
            table: "Entries",
            column: "TransactionId");
    }
}
