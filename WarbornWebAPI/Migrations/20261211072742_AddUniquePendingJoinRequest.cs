using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WarbornWebAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddUniquePendingJoinRequest : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PendingMarker",
                table: "JoinClanRequests",
                type: "int",
                nullable: true,
                computedColumnSql: "CASE WHEN `Status` = 'Pending' THEN 1 ELSE NULL END",
                stored: true);

            migrationBuilder.CreateIndex(
                name: "IX_JoinClanRequests_ClanId_MemberId_PendingMarker",
                table: "JoinClanRequests",
                columns: new[] { "ClanId", "MemberId", "PendingMarker" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_JoinClanRequests_ClanId_MemberId_PendingMarker",
                table: "JoinClanRequests");

            migrationBuilder.DropColumn(
                name: "PendingMarker",
                table: "JoinClanRequests");
        }
    }
}
