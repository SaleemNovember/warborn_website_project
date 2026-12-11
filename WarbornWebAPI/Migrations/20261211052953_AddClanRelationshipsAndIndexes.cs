using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace WarbornWebAPI.Migrations
{
    /// <inheritdoc />
    public partial class AddClanRelationshipsAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Members_ClanId",
                table: "Members",
                column: "ClanId");

            migrationBuilder.CreateIndex(
                name: "IX_JoinClanRequests_ClanId",
                table: "JoinClanRequests",
                column: "ClanId");

            migrationBuilder.CreateIndex(
                name: "IX_JoinClanRequests_MemberId",
                table: "JoinClanRequests",
                column: "MemberId");

            migrationBuilder.CreateIndex(
                name: "IX_Clans_LeaderId",
                table: "Clans",
                column: "LeaderId");

            migrationBuilder.AddForeignKey(
                name: "FK_Clans_Members_LeaderId",
                table: "Clans",
                column: "LeaderId",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_JoinClanRequests_Clans_ClanId",
                table: "JoinClanRequests",
                column: "ClanId",
                principalTable: "Clans",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_JoinClanRequests_Members_MemberId",
                table: "JoinClanRequests",
                column: "MemberId",
                principalTable: "Members",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Members_Clans_ClanId",
                table: "Members",
                column: "ClanId",
                principalTable: "Clans",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Clans_Members_LeaderId",
                table: "Clans");

            migrationBuilder.DropForeignKey(
                name: "FK_JoinClanRequests_Clans_ClanId",
                table: "JoinClanRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_JoinClanRequests_Members_MemberId",
                table: "JoinClanRequests");

            migrationBuilder.DropForeignKey(
                name: "FK_Members_Clans_ClanId",
                table: "Members");

            migrationBuilder.DropIndex(
                name: "IX_Members_ClanId",
                table: "Members");

            migrationBuilder.DropIndex(
                name: "IX_JoinClanRequests_ClanId",
                table: "JoinClanRequests");

            migrationBuilder.DropIndex(
                name: "IX_JoinClanRequests_MemberId",
                table: "JoinClanRequests");

            migrationBuilder.DropIndex(
                name: "IX_Clans_LeaderId",
                table: "Clans");
        }
    }
}
