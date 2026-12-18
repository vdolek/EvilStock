using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class StakingRewards : Migration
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
            .Annotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting,StakingReward")
            .Annotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp")
            .OldAnnotation("Npgsql:Enum:AssetKind", "Currency,Fund,Stock,Crypto")
            .OldAnnotation("Npgsql:Enum:Benchmark", "Sp500,MsciWorld,MsciAcwi,Nasdaq100,Bitcoin,CzechInflation,SavingsAccount")
            .OldAnnotation("Npgsql:Enum:DataSource", "Cnb,Yahoo,Portu,Trading212,Revolut,Trezor,AnyCoin,Blockchain,Csu")
            .OldAnnotation("Npgsql:Enum:ImportOutcome", "Succeeded,SucceededWithWarnings,Failed")
            .OldAnnotation("Npgsql:Enum:KeySource", "Trading212,NodeReal")
            .OldAnnotation("Npgsql:Enum:Platform", "Portu,Trading212,Revolut,Trezor,EmployeeShares")
            .OldAnnotation("Npgsql:Enum:PriceSource", "None,Cnb,Yahoo")
            .OldAnnotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting")
            .OldAnnotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:AssetKind", "Currency,Fund,Stock,Crypto")
            .Annotation("Npgsql:Enum:Benchmark", "Sp500,MsciWorld,MsciAcwi,Nasdaq100,Bitcoin,CzechInflation,SavingsAccount")
            .Annotation("Npgsql:Enum:DataSource", "Cnb,Yahoo,Portu,Trading212,Revolut,Trezor,AnyCoin,Blockchain,Csu")
            .Annotation("Npgsql:Enum:ImportOutcome", "Succeeded,SucceededWithWarnings,Failed")
            .Annotation("Npgsql:Enum:KeySource", "Trading212,NodeReal")
            .Annotation("Npgsql:Enum:Platform", "Portu,Trading212,Revolut,Trezor,EmployeeShares")
            .Annotation("Npgsql:Enum:PriceSource", "None,Cnb,Yahoo")
            .Annotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting")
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
    }
}
