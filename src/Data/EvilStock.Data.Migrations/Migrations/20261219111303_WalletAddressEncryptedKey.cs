using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class WalletAddressEncryptedKey : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<byte[]>(
            name: "EncryptedKey",
            table: "WalletAddresses",
            type: "bytea",
            nullable: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // An encrypted key would be lost; the address column holds only its fingerprint.
        migrationBuilder.Sql("""
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM "WalletAddresses" WHERE "EncryptedKey" IS NOT NULL) THEN
                    RAISE EXCEPTION 'Delete the encrypted Bitcoin account keys first; they cannot be restored.';
                END IF;
            END $$;
            """);

        migrationBuilder.DropColumn(
            name: "EncryptedKey",
            table: "WalletAddresses");
    }
}
