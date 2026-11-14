using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PartnerPortal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PartnerContactsAndAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ManagerRevision",
                table: "Partners",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ManagerUserId",
                table: "Partners",
                type: "integer",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PartnerContacts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PartnerId = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Position = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Phone = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    Email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    IsArchived = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    OrganizationId = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartnerContacts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PartnerContacts_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartnerContacts_Partners_OrganizationId_PartnerId",
                        columns: x => new { x.OrganizationId, x.PartnerId },
                        principalTable: "Partners",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "PartnerManagerChanges",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    PartnerId = table.Column<int>(type: "integer", nullable: false),
                    PreviousUserId = table.Column<int>(type: "integer", nullable: true),
                    NewUserId = table.Column<int>(type: "integer", nullable: true),
                    ActorUserId = table.Column<int>(type: "integer", nullable: false),
                    PreviousLogin = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    NewLogin = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ActorLogin = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    OrganizationId = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PartnerManagerChanges", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PartnerManagerChanges_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartnerManagerChanges_Partners_OrganizationId_PartnerId",
                        columns: x => new { x.OrganizationId, x.PartnerId },
                        principalTable: "Partners",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartnerManagerChanges_Users_OrganizationId_ActorUserId",
                        columns: x => new { x.OrganizationId, x.ActorUserId },
                        principalTable: "Users",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartnerManagerChanges_Users_OrganizationId_NewUserId",
                        columns: x => new { x.OrganizationId, x.NewUserId },
                        principalTable: "Users",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PartnerManagerChanges_Users_OrganizationId_PreviousUserId",
                        columns: x => new { x.OrganizationId, x.PreviousUserId },
                        principalTable: "Users",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Partners_OrganizationId_ManagerUserId",
                table: "Partners",
                columns: new[] { "OrganizationId", "ManagerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_PartnerContacts_OrganizationId_PartnerId",
                table: "PartnerContacts",
                columns: new[] { "OrganizationId", "PartnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_PartnerContacts_PartnerId_IsArchived",
                table: "PartnerContacts",
                columns: new[] { "PartnerId", "IsArchived" });

            migrationBuilder.CreateIndex(
                name: "IX_PartnerManagerChanges_OrganizationId_ActorUserId",
                table: "PartnerManagerChanges",
                columns: new[] { "OrganizationId", "ActorUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_PartnerManagerChanges_OrganizationId_NewUserId",
                table: "PartnerManagerChanges",
                columns: new[] { "OrganizationId", "NewUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_PartnerManagerChanges_OrganizationId_PartnerId",
                table: "PartnerManagerChanges",
                columns: new[] { "OrganizationId", "PartnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_PartnerManagerChanges_OrganizationId_PreviousUserId",
                table: "PartnerManagerChanges",
                columns: new[] { "OrganizationId", "PreviousUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_PartnerManagerChanges_PartnerId_Id",
                table: "PartnerManagerChanges",
                columns: new[] { "PartnerId", "Id" });

            migrationBuilder.AddForeignKey(
                name: "FK_Partners_Users_OrganizationId_ManagerUserId",
                table: "Partners",
                columns: new[] { "OrganizationId", "ManagerUserId" },
                principalTable: "Users",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Partners_Users_OrganizationId_ManagerUserId",
                table: "Partners");

            migrationBuilder.DropTable(
                name: "PartnerContacts");

            migrationBuilder.DropTable(
                name: "PartnerManagerChanges");

            migrationBuilder.DropIndex(
                name: "IX_Partners_OrganizationId_ManagerUserId",
                table: "Partners");

            migrationBuilder.DropColumn(
                name: "ManagerRevision",
                table: "Partners");

            migrationBuilder.DropColumn(
                name: "ManagerUserId",
                table: "Partners");
        }
    }
}
