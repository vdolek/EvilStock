using EvilBrains.EvilStock.Domain.Investments;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class CorporateEvents : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        AddCorporateEventKind(migrationBuilder);

        migrationBuilder.AddColumn<Guid>(
            name: "CorporateEventId",
            table: "Transactions",
            type: "uuid",
            nullable: true);

        CreateCorporateEvents(migrationBuilder);

        migrationBuilder.CreateIndex(
            name: "IX_Transactions_UserId_CorporateEventId",
            table: "Transactions",
            columns: ["UserId", "CorporateEventId"]);

        migrationBuilder.CreateIndex(
            name: "IX_CorporateEvents_FromAssetId",
            table: "CorporateEvents",
            column: "FromAssetId");

        migrationBuilder.CreateIndex(
            name: "IX_CorporateEvents_ToAssetId",
            table: "CorporateEvents",
            column: "ToAssetId");

        migrationBuilder.CreateIndex(
            name: "IX_CorporateEvents_UserId_AccountId",
            table: "CorporateEvents",
            columns: ["UserId", "AccountId"]);

        migrationBuilder.AddForeignKey(
            name: "FK_Transactions_CorporateEvents_UserId_CorporateEventId",
            table: "Transactions",
            columns: ["UserId", "CorporateEventId"],
            principalTable: "CorporateEvents",
            principalColumns: ["UserId", "Id"],
            onDelete: ReferentialAction.Cascade);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Transactions_CorporateEvents_UserId_CorporateEventId",
            table: "Transactions");

        migrationBuilder.DropTable(
            name: "CorporateEvents");

        migrationBuilder.DropIndex(
            name: "IX_Transactions_UserId_CorporateEventId",
            table: "Transactions");

        migrationBuilder.DropColumn(
            name: "CorporateEventId",
            table: "Transactions");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:AssetKind", "Currency,Fund,Stock,Crypto")
            .Annotation("Npgsql:Enum:Benchmark", "Sp500,MsciWorld,MsciAcwi,Nasdaq100,Bitcoin,CzechInflation,SavingsAccount")
            .Annotation("Npgsql:Enum:DataSource", "Cnb,Yahoo,Portu,Trading212,Revolut,Trezor,AnyCoin,Blockchain,Csu")
            .Annotation("Npgsql:Enum:ImportOutcome", "Succeeded,SucceededWithWarnings,Failed")
            .Annotation("Npgsql:Enum:KeySource", "Trading212,NodeReal")
            .Annotation("Npgsql:Enum:Platform", "Portu,Trading212,Revolut,Trezor,EmployeeShares")
            .Annotation("Npgsql:Enum:PriceSource", "None,Cnb,Yahoo")
            .Annotation("Npgsql:Enum:ShareTaxMethod", "Business,Employment,Custom")
            .Annotation("Npgsql:Enum:TaxRateKind", "Daily,Uniform")
            .Annotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting,StakingReward")
            .Annotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp")
            .OldAnnotation("Npgsql:Enum:AssetKind", "Currency,Fund,Stock,Crypto")
            .OldAnnotation("Npgsql:Enum:Benchmark", "Sp500,MsciWorld,MsciAcwi,Nasdaq100,Bitcoin,CzechInflation,SavingsAccount")
            .OldAnnotation("Npgsql:Enum:CorporateEventKind", "SpinOff,Merger")
            .OldAnnotation("Npgsql:Enum:DataSource", "Cnb,Yahoo,Portu,Trading212,Revolut,Trezor,AnyCoin,Blockchain,Csu")
            .OldAnnotation("Npgsql:Enum:ImportOutcome", "Succeeded,SucceededWithWarnings,Failed")
            .OldAnnotation("Npgsql:Enum:KeySource", "Trading212,NodeReal")
            .OldAnnotation("Npgsql:Enum:Platform", "Portu,Trading212,Revolut,Trezor,EmployeeShares")
            .OldAnnotation("Npgsql:Enum:PriceSource", "None,Cnb,Yahoo")
            .OldAnnotation("Npgsql:Enum:ShareTaxMethod", "Business,Employment,Custom")
            .OldAnnotation("Npgsql:Enum:TaxRateKind", "Daily,Uniform")
            .OldAnnotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting,StakingReward")
            .OldAnnotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp");
    }

    private static void CreateCorporateEvents(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CorporateEvents",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                Kind = table.Column<CorporateEventKind>(type: "\"CorporateEventKind\"", nullable: false),
                Day = table.Column<DateOnly>(type: "date", nullable: false),
                SourceKeys = table.Column<string[]>(type: "text[]", nullable: false),
                FromAssetId = table.Column<Guid>(type: "uuid", nullable: false),
                ToAssetId = table.Column<Guid>(type: "uuid", nullable: false),
                FromQuantity = table.Column<decimal>(type: "numeric(38,18)", nullable: false, precision: 38, scale: 18),
                ToQuantity = table.Column<decimal>(type: "numeric(38,18)", nullable: false, precision: 38, scale: 18),
                CostShare = table.Column<decimal>(type: "numeric(38,18)", nullable: false, precision: 38, scale: 18),
                Cash = table.Column<decimal>(type: "numeric(38,18)", nullable: true, precision: 38, scale: 18),
                KeepsAcquisitionDay = table.Column<bool>(type: "boolean", nullable: false),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_CorporateEvents", static x => x.Id);
                table.UniqueConstraint("AK_CorporateEvents_UserId_Id", static x => new { x.UserId, x.Id });
                table.ForeignKey(
                    name: "FK_CorporateEvents_Accounts_UserId_AccountId",
                    columns: static x => new { x.UserId, x.AccountId },
                    principalTable: "Accounts",
                    principalColumns: ["UserId", "Id"],
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "FK_CorporateEvents_Assets_FromAssetId",
                    column: static x => x.FromAssetId,
                    principalTable: "Assets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CorporateEvents_Assets_ToAssetId",
                    column: static x => x.ToAssetId,
                    principalTable: "Assets",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_CorporateEvents_Users_UserId",
                    column: static x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });
    }

    private static void AddCorporateEventKind(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:AssetKind", "Currency,Fund,Stock,Crypto")
            .Annotation("Npgsql:Enum:Benchmark", "Sp500,MsciWorld,MsciAcwi,Nasdaq100,Bitcoin,CzechInflation,SavingsAccount")
            .Annotation("Npgsql:Enum:CorporateEventKind", "SpinOff,Merger")
            .Annotation("Npgsql:Enum:DataSource", "Cnb,Yahoo,Portu,Trading212,Revolut,Trezor,AnyCoin,Blockchain,Csu")
            .Annotation("Npgsql:Enum:ImportOutcome", "Succeeded,SucceededWithWarnings,Failed")
            .Annotation("Npgsql:Enum:KeySource", "Trading212,NodeReal")
            .Annotation("Npgsql:Enum:Platform", "Portu,Trading212,Revolut,Trezor,EmployeeShares")
            .Annotation("Npgsql:Enum:PriceSource", "None,Cnb,Yahoo")
            .Annotation("Npgsql:Enum:ShareTaxMethod", "Business,Employment,Custom")
            .Annotation("Npgsql:Enum:TaxRateKind", "Daily,Uniform")
            .Annotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting,StakingReward")
            .Annotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp")
            .OldAnnotation("Npgsql:Enum:AssetKind", "Currency,Fund,Stock,Crypto")
            .OldAnnotation("Npgsql:Enum:Benchmark", "Sp500,MsciWorld,MsciAcwi,Nasdaq100,Bitcoin,CzechInflation,SavingsAccount")
            .OldAnnotation("Npgsql:Enum:DataSource", "Cnb,Yahoo,Portu,Trading212,Revolut,Trezor,AnyCoin,Blockchain,Csu")
            .OldAnnotation("Npgsql:Enum:ImportOutcome", "Succeeded,SucceededWithWarnings,Failed")
            .OldAnnotation("Npgsql:Enum:KeySource", "Trading212,NodeReal")
            .OldAnnotation("Npgsql:Enum:Platform", "Portu,Trading212,Revolut,Trezor,EmployeeShares")
            .OldAnnotation("Npgsql:Enum:PriceSource", "None,Cnb,Yahoo")
            .OldAnnotation("Npgsql:Enum:ShareTaxMethod", "Business,Employment,Custom")
            .OldAnnotation("Npgsql:Enum:TaxRateKind", "Daily,Uniform")
            .OldAnnotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting,StakingReward")
            .OldAnnotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp");
    }
}
