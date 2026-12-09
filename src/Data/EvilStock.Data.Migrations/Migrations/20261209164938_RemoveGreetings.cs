using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EvilBrains.EvilStock.Data.Migrations.Migrations;

public partial class RemoveGreetings : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "Greetings");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Greetings",
            columns: static table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                Created = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                Text = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
            },
            constraints: static table =>
            {
                table.PrimaryKey("PK_Greetings", static x => x.Id);
            });
    }
}
