using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WarbornWebAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddClanNameToMember : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ClanName",
                table: "Members",
                type: "longtext",
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ClanName",
                table: "Members");
        }
    }
}
