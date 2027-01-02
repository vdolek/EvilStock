using EvilBrains.EvilStock.Domain.Taxes;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class TaxYearRates : Migration
{
    /// <inheritdoc />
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
            .OldAnnotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting,StakingReward")
            .OldAnnotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp");

        migrationBuilder.CreateTable(
            name: "TaxYearRates",
            columns: static table => new
            {
                UserId = table.Column<Guid>(type: "uuid", nullable: false),
                Year = table.Column<int>(type: "integer", nullable: false),
                Kind = table.Column<TaxRateKind>(type: "\"TaxRateKind\"", nullable: false),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_TaxYearRates", static x => new { x.UserId, x.Year });
                table.ForeignKey(
                    name: "FK_TaxYearRates_Users_UserId",
                    column: static x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "TaxYearRates");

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
            .OldAnnotation("Npgsql:Enum:ShareTaxMethod", "Business,Employment,Custom")
            .OldAnnotation("Npgsql:Enum:TaxRateKind", "Daily,Uniform")
            .OldAnnotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting,StakingReward")
            .OldAnnotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp");
    }
}
