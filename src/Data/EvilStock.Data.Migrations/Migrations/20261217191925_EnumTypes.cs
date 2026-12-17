using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class EnumTypes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AlterDatabase()
            .Annotation("Npgsql:Enum:AssetKind", "Currency,Fund,Stock,Crypto")
            .Annotation("Npgsql:Enum:DataSource", "Cnb,Yahoo,Portu,Trading212,Revolut,Trezor,AnyCoin,Blockchain")
            .Annotation("Npgsql:Enum:ImportOutcome", "Succeeded,SucceededWithWarnings,Failed")
            .Annotation("Npgsql:Enum:KeySource", "Trading212,NodeReal")
            .Annotation("Npgsql:Enum:Platform", "Portu,Trading212,Revolut,Trezor,EmployeeShares")
            .Annotation("Npgsql:Enum:PriceSource", "None,Cnb,Yahoo")
            .Annotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting")
            .Annotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp");

        // The numbers were the positions of the values, counted from 1; PriceSource counted from 0.
        migrationBuilder.Sql("""
            ALTER TABLE "Accounts" ALTER COLUMN "Platform" TYPE "Platform" USING (enum_range(NULL::"Platform"))["Platform"];
            ALTER TABLE "Assets" ALTER COLUMN "Kind" TYPE "AssetKind" USING (enum_range(NULL::"AssetKind"))["Kind"];
            ALTER TABLE "Assets" ALTER COLUMN "PriceSource" TYPE "PriceSource" USING (enum_range(NULL::"PriceSource"))["PriceSource" + 1];
            ALTER TABLE "ImportRuns" ALTER COLUMN "Source" TYPE "DataSource" USING (enum_range(NULL::"DataSource"))["Source"];
            ALTER TABLE "ImportRuns" ALTER COLUMN "Outcome" TYPE "ImportOutcome" USING (enum_range(NULL::"ImportOutcome"))["Outcome"];
            ALTER TABLE "SourceKeys" ALTER COLUMN "Source" TYPE "KeySource" USING (enum_range(NULL::"KeySource"))["Source"];
            ALTER TABLE "Transactions" ALTER COLUMN "Kind" TYPE "TransactionKind" USING (enum_range(NULL::"TransactionKind"))["Kind"];
            ALTER TABLE "WalletAddresses" ALTER COLUMN "Network" TYPE "WalletNetwork" USING (enum_range(NULL::"WalletNetwork"))["Network"];
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE "Accounts" ALTER COLUMN "Platform" TYPE integer USING array_position(enum_range(NULL::"Platform"), "Platform");
            ALTER TABLE "Assets" ALTER COLUMN "Kind" TYPE integer USING array_position(enum_range(NULL::"AssetKind"), "Kind");
            ALTER TABLE "Assets" ALTER COLUMN "PriceSource" TYPE integer USING array_position(enum_range(NULL::"PriceSource"), "PriceSource") - 1;
            ALTER TABLE "ImportRuns" ALTER COLUMN "Source" TYPE integer USING array_position(enum_range(NULL::"DataSource"), "Source");
            ALTER TABLE "ImportRuns" ALTER COLUMN "Outcome" TYPE integer USING array_position(enum_range(NULL::"ImportOutcome"), "Outcome");
            ALTER TABLE "SourceKeys" ALTER COLUMN "Source" TYPE integer USING array_position(enum_range(NULL::"KeySource"), "Source");
            ALTER TABLE "Transactions" ALTER COLUMN "Kind" TYPE integer USING array_position(enum_range(NULL::"TransactionKind"), "Kind");
            ALTER TABLE "WalletAddresses" ALTER COLUMN "Network" TYPE integer USING array_position(enum_range(NULL::"WalletNetwork"), "Network");
            """);

        migrationBuilder.AlterDatabase()
            .OldAnnotation("Npgsql:Enum:AssetKind", "Currency,Fund,Stock,Crypto")
            .OldAnnotation("Npgsql:Enum:DataSource", "Cnb,Yahoo,Portu,Trading212,Revolut,Trezor,AnyCoin,Blockchain")
            .OldAnnotation("Npgsql:Enum:ImportOutcome", "Succeeded,SucceededWithWarnings,Failed")
            .OldAnnotation("Npgsql:Enum:KeySource", "Trading212,NodeReal")
            .OldAnnotation("Npgsql:Enum:Platform", "Portu,Trading212,Revolut,Trezor,EmployeeShares")
            .OldAnnotation("Npgsql:Enum:PriceSource", "None,Cnb,Yahoo")
            .OldAnnotation("Npgsql:Enum:TransactionKind", "Deposit,Withdrawal,Buy,Sell,CurrencyExchange,Dividend,CapitalReturn,Fee,TransferOut,TransferIn,Interest,StockSplit,Reward,Exchange,Vesting")
            .OldAnnotation("Npgsql:Enum:WalletNetwork", "Bitcoin,Ethereum,BnbSmartChain,Solana,Xrp");
    }
}
