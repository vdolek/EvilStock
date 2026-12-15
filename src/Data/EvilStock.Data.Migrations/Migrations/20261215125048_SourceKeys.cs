using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class SourceKeys : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SourceKeys",
            columns: static table => new
            {
                Source = table.Column<int>(type: "integer", nullable: false),
                Secret = table.Column<byte[]>(type: "bytea", nullable: false),
                Hint = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                Saved = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
            },
            constraints: static table => table.PrimaryKey("PK_SourceKeys", static x => x.Source));
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "SourceKeys");
    }
}
