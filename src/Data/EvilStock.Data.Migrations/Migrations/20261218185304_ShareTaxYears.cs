using EvilBrains.EvilStock.Domain.Taxes;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class ShareTaxYearsTable : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:AssetKind", "Currency,Fund,Stock,Crypto")
            .Annotation("Npgsql:Enum:Benchmark", "Sp500,MsciWorld,MsciAcwi,Nasdaq100,Bitcoin,CzechInflation,SavingsAccount")
            .Annotation("Npgsql:Enum:DataSource", "Cnb,Yahoo,Portu,Trading212,Revolut,Trezor,AnyCoin,Blockchain,Csu")
            .Annotation("Npgsql:Enum:ImportOutcome", "Succeeded,SucceededWithWarnings,Failed")
            .Annotation("Npgsql:Enum:KeySource", "Trading212,NodeReal")
            .Annotation("Npgsql:Enum:Platform", "Portu,Trading212,Revolut,Trezor,EmployeeShares")
            .Annotation("Npgsql:Enum:PriceSource", "None,Cnb,Yahoo")
            .Annotation("Npgsql:Enum:ShareTaxMethod", "Business,Employment,Custom")
            .Annotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting,StakingReward")
            .Annotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp")
            .OldAnnotation("Npgsql:Enum:AssetKind", "Currency,Fund,Stock,Crypto")
            .OldAnnotation("Npgsql:Enum:Benchmark", "Sp500,MsciWorld,MsciAcwi,Nasdaq100,Bitcoin,CzechInflation,SavingsAccount")
            .OldAnnotation("Npgsql:Enum:DataSource", "Cnb,Yahoo,Portu,Trading212,Revolut,Trezor,AnyCoin,Blockchain,Csu")
            .OldAnnotation("Npgsql:Enum:ImportOutcome", "Succeeded,SucceededWithWarnings,Failed")
            .OldAnnotation("Npgsql:Enum:KeySource", "Trading212,NodeReal")
            .OldAnnotation("Npgsql:Enum:Platform", "Portu,Trading212,Revolut,Trezor,EmployeeShares")
            .OldAnnotation("Npgsql:Enum:PriceSource", "None,Cnb,Yahoo")
            .OldAnnotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting,StakingReward")
            .OldAnnotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp");

        migrationBuilder.CreateTable(
            name: "ShareTaxYears",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                Year = table.Column<int>(type: "integer", nullable: false),
                Method = table.Column<ShareTaxMethod>(type: "\"ShareTaxMethod\"", nullable: false),
                IncomeTaxRate = table.Column<decimal>(type: "numeric(38,18)", nullable: false, precision: 38, scale: 18),
                SocialRate = table.Column<decimal>(type: "numeric(38,18)", nullable: false, precision: 38, scale: 18),
                SocialBase = table.Column<decimal>(type: "numeric(38,18)", nullable: false, precision: 38, scale: 18),
                HealthRate = table.Column<decimal>(type: "numeric(38,18)", nullable: false, precision: 38, scale: 18),
                HealthBase = table.Column<decimal>(type: "numeric(38,18)", nullable: false, precision: 38, scale: 18),
                AboveSocialMaximum = table.Column<bool>(type: "boolean", nullable: false),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_ShareTaxYears", static x => x.Id);
                table.ForeignKey(
                    name: "FK_ShareTaxYears_Accounts_AccountId",
                    column: static x => x.AccountId,
                    principalTable: "Accounts",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ShareTaxYears_AccountId_Year",
            table: "ShareTaxYears",
            columns: ["AccountId", "Year"],
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ShareTaxYears");

        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:AssetKind", "Currency,Fund,Stock,Crypto")
            .Annotation("Npgsql:Enum:Benchmark", "Sp500,MsciWorld,MsciAcwi,Nasdaq100,Bitcoin,CzechInflation,SavingsAccount")
            .Annotation("Npgsql:Enum:DataSource", "Cnb,Yahoo,Portu,Trading212,Revolut,Trezor,AnyCoin,Blockchain,Csu")
            .Annotation("Npgsql:Enum:ImportOutcome", "Succeeded,SucceededWithWarnings,Failed")
            .Annotation("Npgsql:Enum:KeySource", "Trading212,NodeReal")
            .Annotation("Npgsql:Enum:Platform", "Portu,Trading212,Revolut,Trezor,EmployeeShares")
            .Annotation("Npgsql:Enum:PriceSource", "None,Cnb,Yahoo")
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
            .OldAnnotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting,StakingReward")
            .OldAnnotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp");
    }
}
