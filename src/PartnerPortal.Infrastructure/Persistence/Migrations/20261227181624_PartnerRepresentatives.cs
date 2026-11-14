using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartnerPortal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PartnerRepresentatives : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PartnerId",
                table: "OrganizationInvitations",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationInvitations_OrganizationId_PartnerId",
                table: "OrganizationInvitations",
                columns: new[] { "OrganizationId", "PartnerId" });

            migrationBuilder.AddForeignKey(
                name: "FK_OrganizationInvitations_Partners_OrganizationId_PartnerId",
                table: "OrganizationInvitations",
                columns: new[] { "OrganizationId", "PartnerId" },
                principalTable: "Partners",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_OrganizationInvitations_Partners_OrganizationId_PartnerId",
                table: "OrganizationInvitations");

            migrationBuilder.DropIndex(
                name: "IX_OrganizationInvitations_OrganizationId_PartnerId",
                table: "OrganizationInvitations");

            migrationBuilder.DropColumn(
                name: "PartnerId",
                table: "OrganizationInvitations");
        }
    }
}
