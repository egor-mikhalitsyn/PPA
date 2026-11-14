using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PartnerPortal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class OrganizationIsolation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AdminAudits_Users_ActorUserId",
                table: "AdminAudits");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeFavorites_KnowledgeMaterials_MaterialId",
                table: "KnowledgeFavorites");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeFavorites_Users_UserId",
                table: "KnowledgeFavorites");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeMaterials_KnowledgeCategories_CategoryId",
                table: "KnowledgeMaterials");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeMaterials_Users_UpdatedByUserId",
                table: "KnowledgeMaterials");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeProgress_KnowledgeMaterials_MaterialId",
                table: "KnowledgeProgress");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeProgress_Users_UserId",
                table: "KnowledgeProgress");

            migrationBuilder.DropForeignKey(
                name: "FK_LeadHistoryEvents_Partners_PartnerId",
                table: "LeadHistoryEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_LeadObservations_Partners_PartnerId",
                table: "LeadObservations");

            migrationBuilder.DropForeignKey(
                name: "FK_PartnerManagers_Partners_PartnerId",
                table: "PartnerManagers");

            migrationBuilder.DropForeignKey(
                name: "FK_PartnerNotifications_Partners_PartnerId",
                table: "PartnerNotifications");

            migrationBuilder.DropForeignKey(
                name: "FK_PartnerQuestions_Partners_PartnerId",
                table: "PartnerQuestions");

            migrationBuilder.DropForeignKey(
                name: "FK_RewardEntries_Partners_PartnerId",
                table: "RewardEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_RewardEntries_RewardTerms_TermsId",
                table: "RewardEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_RewardTerms_Partners_PartnerId",
                table: "RewardTerms");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Partners_PartnerId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_Login",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_PartnerId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_StatusMappings_AmoPipelineId_AmoStatusId",
                table: "StatusMappings");

            migrationBuilder.DropIndex(
                name: "IX_RewardTerms_PartnerId_Service_EffectiveFrom",
                table: "RewardTerms");

            migrationBuilder.DropIndex(
                name: "IX_RewardTerms_Service_EffectiveFrom",
                table: "RewardTerms");

            migrationBuilder.DropIndex(
                name: "IX_RewardEntries_PartnerId_LeadId_ReceiptId",
                table: "RewardEntries");

            migrationBuilder.DropIndex(
                name: "IX_RewardEntries_TermsId",
                table: "RewardEntries");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProgramSettings",
                table: "ProgramSettings");

            migrationBuilder.DropIndex(
                name: "IX_ProgramOfferings_Code",
                table: "ProgramOfferings");

            migrationBuilder.DropIndex(
                name: "IX_Partners_AmoPartnerIdentifier",
                table: "Partners");

            migrationBuilder.DropIndex(
                name: "IX_Partners_AmoTag",
                table: "Partners");

            migrationBuilder.DropIndex(
                name: "IX_PartnerNotifications_PartnerId_EventKey",
                table: "PartnerNotifications");

            migrationBuilder.DropIndex(
                name: "IX_PartnerManagers_PartnerId",
                table: "PartnerManagers");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeProgress_MaterialId",
                table: "KnowledgeProgress");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeMaterials_CategoryId",
                table: "KnowledgeMaterials");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeMaterials_SeedKey",
                table: "KnowledgeMaterials");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeMaterials_UpdatedByUserId",
                table: "KnowledgeMaterials");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeFavorites_MaterialId",
                table: "KnowledgeFavorites");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeCategories_SeedKey",
                table: "KnowledgeCategories");

            migrationBuilder.DropIndex(
                name: "IX_ClientResources_ShareKey",
                table: "ClientResources");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AmoCrmTokens",
                table: "AmoCrmTokens");

            migrationBuilder.DropIndex(
                name: "IX_AdminAudits_ActorUserId",
                table: "AdminAudits");

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "StatusMappings",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "RewardTerms",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "RewardEntries",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "ProgramSettings",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "ProgramOfferings",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "Partners",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "PartnerQuestions",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "PartnerNotifications",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "PartnerManagers",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "LeadObservations",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "LeadHistoryEvents",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "KnowledgeProgress",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "KnowledgeMaterials",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "KnowledgeFavorites",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "KnowledgeCategories",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "ClientResources",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "AmoCrmTokens",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "OrganizationId",
                table: "AdminAudits",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Users_OrganizationId_Id",
                table: "Users",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_RewardTerms_OrganizationId_Id",
                table: "RewardTerms",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProgramSettings",
                table: "ProgramSettings",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_Partners_OrganizationId_Id",
                table: "Partners",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_KnowledgeMaterials_OrganizationId_Id",
                table: "KnowledgeMaterials",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_KnowledgeCategories_OrganizationId_Id",
                table: "KnowledgeCategories",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.AddPrimaryKey(
                name: "PK_AmoCrmTokens",
                table: "AmoCrmTokens",
                columns: new[] { "OrganizationId", "Id" });

            migrationBuilder.CreateTable(
                name: "Organizations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Slug = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    OwnerUserId = table.Column<int>(type: "integer", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Organizations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Organizations_Users_Id_OwnerUserId",
                        columns: x => new { x.Id, x.OwnerUserId },
                        principalTable: "Users",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationCrmConnections",
                columns: table => new
                {
                    OrganizationId = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    Id = table.Column<int>(type: "integer", nullable: false),
                    SettingsJson = table.Column<string>(type: "text", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationCrmConnections", x => new { x.OrganizationId, x.Id });
                    table.ForeignKey(
                        name: "FK_OrganizationCrmConnections_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationInvitations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExpiresAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UsedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    CreatedByUserId = table.Column<int>(type: "integer", nullable: false),
                    OrganizationId = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationInvitations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OrganizationInvitations_Organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "Organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OrganizationInvitations_Users_OrganizationId_CreatedByUserId",
                        columns: x => new { x.OrganizationId, x.CreatedByUserId },
                        principalTable: "Users",
                        principalColumns: new[] { "OrganizationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "Organizations",
                columns: new[] { "Id", "CreatedAt", "IsActive", "Name", "OwnerUserId", "Slug" },
                values: new object[] { 1, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc), true, "Первая компания", null, "default" });

            migrationBuilder.Sql("SELECT setval(pg_get_serial_sequence('\"Organizations\"', 'Id'), GREATEST(1, (SELECT COALESCE(MAX(\"Id\"), 0) FROM \"Organizations\")), true)");
            migrationBuilder.Sql("UPDATE \"Organizations\" SET \"OwnerUserId\" = (SELECT \"Id\" FROM \"Users\" WHERE \"OrganizationId\" = 1 AND \"Role\" = 'Admin' ORDER BY \"Id\" LIMIT 1), \"Name\" = COALESCE((SELECT \"CompanyName\" FROM \"ProgramSettings\" WHERE \"OrganizationId\" = 1 AND \"Id\" = 1), \"Name\") WHERE \"Id\" = 1");

            migrationBuilder.CreateIndex(
                name: "IX_Users_OrganizationId_Login",
                table: "Users",
                columns: new[] { "OrganizationId", "Login" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_OrganizationId_PartnerId",
                table: "Users",
                columns: new[] { "OrganizationId", "PartnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_StatusMappings_OrganizationId_AmoPipelineId_AmoStatusId",
                table: "StatusMappings",
                columns: new[] { "OrganizationId", "AmoPipelineId", "AmoStatusId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RewardTerms_OrganizationId_PartnerId_Service_EffectiveFrom",
                table: "RewardTerms",
                columns: new[] { "OrganizationId", "PartnerId", "Service", "EffectiveFrom" },
                unique: true,
                filter: "\"PartnerId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RewardTerms_OrganizationId_Service_EffectiveFrom",
                table: "RewardTerms",
                columns: new[] { "OrganizationId", "Service", "EffectiveFrom" },
                unique: true,
                filter: "\"PartnerId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RewardEntries_OrganizationId_PartnerId_LeadId_ReceiptId",
                table: "RewardEntries",
                columns: new[] { "OrganizationId", "PartnerId", "LeadId", "ReceiptId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RewardEntries_OrganizationId_TermsId",
                table: "RewardEntries",
                columns: new[] { "OrganizationId", "TermsId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProgramOfferings_OrganizationId_Code",
                table: "ProgramOfferings",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Partners_OrganizationId_AmoPartnerIdentifier",
                table: "Partners",
                columns: new[] { "OrganizationId", "AmoPartnerIdentifier" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Partners_OrganizationId_AmoTag",
                table: "Partners",
                columns: new[] { "OrganizationId", "AmoTag" },
                unique: true,
                filter: "\"AmoTag\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PartnerQuestions_OrganizationId_PartnerId",
                table: "PartnerQuestions",
                columns: new[] { "OrganizationId", "PartnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_PartnerNotifications_OrganizationId_PartnerId_EventKey",
                table: "PartnerNotifications",
                columns: new[] { "OrganizationId", "PartnerId", "EventKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PartnerManagers_OrganizationId_PartnerId",
                table: "PartnerManagers",
                columns: new[] { "OrganizationId", "PartnerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeadObservations_OrganizationId_PartnerId",
                table: "LeadObservations",
                columns: new[] { "OrganizationId", "PartnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_LeadHistoryEvents_OrganizationId_PartnerId",
                table: "LeadHistoryEvents",
                columns: new[] { "OrganizationId", "PartnerId" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeProgress_OrganizationId_MaterialId",
                table: "KnowledgeProgress",
                columns: new[] { "OrganizationId", "MaterialId" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeProgress_OrganizationId_UserId",
                table: "KnowledgeProgress",
                columns: new[] { "OrganizationId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeMaterials_OrganizationId_CategoryId",
                table: "KnowledgeMaterials",
                columns: new[] { "OrganizationId", "CategoryId" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeMaterials_OrganizationId_SeedKey",
                table: "KnowledgeMaterials",
                columns: new[] { "OrganizationId", "SeedKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeMaterials_OrganizationId_UpdatedByUserId",
                table: "KnowledgeMaterials",
                columns: new[] { "OrganizationId", "UpdatedByUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeFavorites_OrganizationId_MaterialId",
                table: "KnowledgeFavorites",
                columns: new[] { "OrganizationId", "MaterialId" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeFavorites_OrganizationId_UserId",
                table: "KnowledgeFavorites",
                columns: new[] { "OrganizationId", "UserId" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeCategories_OrganizationId_SeedKey",
                table: "KnowledgeCategories",
                columns: new[] { "OrganizationId", "SeedKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClientResources_OrganizationId_ShareKey",
                table: "ClientResources",
                columns: new[] { "OrganizationId", "ShareKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdminAudits_OrganizationId_ActorUserId",
                table: "AdminAudits",
                columns: new[] { "OrganizationId", "ActorUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationInvitations_OrganizationId_CreatedByUserId",
                table: "OrganizationInvitations",
                columns: new[] { "OrganizationId", "CreatedByUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationInvitations_OrganizationId_TokenHash",
                table: "OrganizationInvitations",
                columns: new[] { "OrganizationId", "TokenHash" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Organizations_Id_OwnerUserId",
                table: "Organizations",
                columns: new[] { "Id", "OwnerUserId" });

            migrationBuilder.CreateIndex(
                name: "IX_Organizations_Slug",
                table: "Organizations",
                column: "Slug",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_AdminAudits_Organizations_OrganizationId",
                table: "AdminAudits",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AdminAudits_Users_OrganizationId_ActorUserId",
                table: "AdminAudits",
                columns: new[] { "OrganizationId", "ActorUserId" },
                principalTable: "Users",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_AmoCrmTokens_Organizations_OrganizationId",
                table: "AmoCrmTokens",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ClientResources_Organizations_OrganizationId",
                table: "ClientResources",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeCategories_Organizations_OrganizationId",
                table: "KnowledgeCategories",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeFavorites_KnowledgeMaterials_OrganizationId_Materi~",
                table: "KnowledgeFavorites",
                columns: new[] { "OrganizationId", "MaterialId" },
                principalTable: "KnowledgeMaterials",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeFavorites_Organizations_OrganizationId",
                table: "KnowledgeFavorites",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeFavorites_Users_OrganizationId_UserId",
                table: "KnowledgeFavorites",
                columns: new[] { "OrganizationId", "UserId" },
                principalTable: "Users",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeMaterials_KnowledgeCategories_OrganizationId_Categ~",
                table: "KnowledgeMaterials",
                columns: new[] { "OrganizationId", "CategoryId" },
                principalTable: "KnowledgeCategories",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeMaterials_Organizations_OrganizationId",
                table: "KnowledgeMaterials",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeMaterials_Users_OrganizationId_UpdatedByUserId",
                table: "KnowledgeMaterials",
                columns: new[] { "OrganizationId", "UpdatedByUserId" },
                principalTable: "Users",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeProgress_KnowledgeMaterials_OrganizationId_Materia~",
                table: "KnowledgeProgress",
                columns: new[] { "OrganizationId", "MaterialId" },
                principalTable: "KnowledgeMaterials",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeProgress_Organizations_OrganizationId",
                table: "KnowledgeProgress",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeProgress_Users_OrganizationId_UserId",
                table: "KnowledgeProgress",
                columns: new[] { "OrganizationId", "UserId" },
                principalTable: "Users",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_LeadHistoryEvents_Organizations_OrganizationId",
                table: "LeadHistoryEvents",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LeadHistoryEvents_Partners_OrganizationId_PartnerId",
                table: "LeadHistoryEvents",
                columns: new[] { "OrganizationId", "PartnerId" },
                principalTable: "Partners",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LeadObservations_Organizations_OrganizationId",
                table: "LeadObservations",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LeadObservations_Partners_OrganizationId_PartnerId",
                table: "LeadObservations",
                columns: new[] { "OrganizationId", "PartnerId" },
                principalTable: "Partners",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PartnerManagers_Organizations_OrganizationId",
                table: "PartnerManagers",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PartnerManagers_Partners_OrganizationId_PartnerId",
                table: "PartnerManagers",
                columns: new[] { "OrganizationId", "PartnerId" },
                principalTable: "Partners",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PartnerNotifications_Organizations_OrganizationId",
                table: "PartnerNotifications",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PartnerNotifications_Partners_OrganizationId_PartnerId",
                table: "PartnerNotifications",
                columns: new[] { "OrganizationId", "PartnerId" },
                principalTable: "Partners",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PartnerQuestions_Organizations_OrganizationId",
                table: "PartnerQuestions",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PartnerQuestions_Partners_OrganizationId_PartnerId",
                table: "PartnerQuestions",
                columns: new[] { "OrganizationId", "PartnerId" },
                principalTable: "Partners",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Partners_Organizations_OrganizationId",
                table: "Partners",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProgramOfferings_Organizations_OrganizationId",
                table: "ProgramOfferings",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProgramSettings_Organizations_OrganizationId",
                table: "ProgramSettings",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RewardEntries_Organizations_OrganizationId",
                table: "RewardEntries",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RewardEntries_Partners_OrganizationId_PartnerId",
                table: "RewardEntries",
                columns: new[] { "OrganizationId", "PartnerId" },
                principalTable: "Partners",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RewardEntries_RewardTerms_OrganizationId_TermsId",
                table: "RewardEntries",
                columns: new[] { "OrganizationId", "TermsId" },
                principalTable: "RewardTerms",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RewardTerms_Organizations_OrganizationId",
                table: "RewardTerms",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RewardTerms_Partners_OrganizationId_PartnerId",
                table: "RewardTerms",
                columns: new[] { "OrganizationId", "PartnerId" },
                principalTable: "Partners",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_StatusMappings_Organizations_OrganizationId",
                table: "StatusMappings",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Organizations_OrganizationId",
                table: "Users",
                column: "OrganizationId",
                principalTable: "Organizations",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Partners_OrganizationId_PartnerId",
                table: "Users",
                columns: new[] { "OrganizationId", "PartnerId" },
                principalTable: "Partners",
                principalColumns: new[] { "OrganizationId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DO $$ BEGIN IF EXISTS (SELECT 1 FROM \"Organizations\" WHERE \"Id\" <> 1) THEN RAISE EXCEPTION 'Export additional organizations before rolling back tenant isolation'; END IF; END $$;");
            migrationBuilder.DropForeignKey(
                name: "FK_AdminAudits_Organizations_OrganizationId",
                table: "AdminAudits");

            migrationBuilder.DropForeignKey(
                name: "FK_AdminAudits_Users_OrganizationId_ActorUserId",
                table: "AdminAudits");

            migrationBuilder.DropForeignKey(
                name: "FK_AmoCrmTokens_Organizations_OrganizationId",
                table: "AmoCrmTokens");

            migrationBuilder.DropForeignKey(
                name: "FK_ClientResources_Organizations_OrganizationId",
                table: "ClientResources");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeCategories_Organizations_OrganizationId",
                table: "KnowledgeCategories");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeFavorites_KnowledgeMaterials_OrganizationId_Materi~",
                table: "KnowledgeFavorites");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeFavorites_Organizations_OrganizationId",
                table: "KnowledgeFavorites");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeFavorites_Users_OrganizationId_UserId",
                table: "KnowledgeFavorites");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeMaterials_KnowledgeCategories_OrganizationId_Categ~",
                table: "KnowledgeMaterials");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeMaterials_Organizations_OrganizationId",
                table: "KnowledgeMaterials");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeMaterials_Users_OrganizationId_UpdatedByUserId",
                table: "KnowledgeMaterials");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeProgress_KnowledgeMaterials_OrganizationId_Materia~",
                table: "KnowledgeProgress");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeProgress_Organizations_OrganizationId",
                table: "KnowledgeProgress");

            migrationBuilder.DropForeignKey(
                name: "FK_KnowledgeProgress_Users_OrganizationId_UserId",
                table: "KnowledgeProgress");

            migrationBuilder.DropForeignKey(
                name: "FK_LeadHistoryEvents_Organizations_OrganizationId",
                table: "LeadHistoryEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_LeadHistoryEvents_Partners_OrganizationId_PartnerId",
                table: "LeadHistoryEvents");

            migrationBuilder.DropForeignKey(
                name: "FK_LeadObservations_Organizations_OrganizationId",
                table: "LeadObservations");

            migrationBuilder.DropForeignKey(
                name: "FK_LeadObservations_Partners_OrganizationId_PartnerId",
                table: "LeadObservations");

            migrationBuilder.DropForeignKey(
                name: "FK_PartnerManagers_Organizations_OrganizationId",
                table: "PartnerManagers");

            migrationBuilder.DropForeignKey(
                name: "FK_PartnerManagers_Partners_OrganizationId_PartnerId",
                table: "PartnerManagers");

            migrationBuilder.DropForeignKey(
                name: "FK_PartnerNotifications_Organizations_OrganizationId",
                table: "PartnerNotifications");

            migrationBuilder.DropForeignKey(
                name: "FK_PartnerNotifications_Partners_OrganizationId_PartnerId",
                table: "PartnerNotifications");

            migrationBuilder.DropForeignKey(
                name: "FK_PartnerQuestions_Organizations_OrganizationId",
                table: "PartnerQuestions");

            migrationBuilder.DropForeignKey(
                name: "FK_PartnerQuestions_Partners_OrganizationId_PartnerId",
                table: "PartnerQuestions");

            migrationBuilder.DropForeignKey(
                name: "FK_Partners_Organizations_OrganizationId",
                table: "Partners");

            migrationBuilder.DropForeignKey(
                name: "FK_ProgramOfferings_Organizations_OrganizationId",
                table: "ProgramOfferings");

            migrationBuilder.DropForeignKey(
                name: "FK_ProgramSettings_Organizations_OrganizationId",
                table: "ProgramSettings");

            migrationBuilder.DropForeignKey(
                name: "FK_RewardEntries_Organizations_OrganizationId",
                table: "RewardEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_RewardEntries_Partners_OrganizationId_PartnerId",
                table: "RewardEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_RewardEntries_RewardTerms_OrganizationId_TermsId",
                table: "RewardEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_RewardTerms_Organizations_OrganizationId",
                table: "RewardTerms");

            migrationBuilder.DropForeignKey(
                name: "FK_RewardTerms_Partners_OrganizationId_PartnerId",
                table: "RewardTerms");

            migrationBuilder.DropForeignKey(
                name: "FK_StatusMappings_Organizations_OrganizationId",
                table: "StatusMappings");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Organizations_OrganizationId",
                table: "Users");

            migrationBuilder.DropForeignKey(
                name: "FK_Users_Partners_OrganizationId_PartnerId",
                table: "Users");

            migrationBuilder.DropTable(
                name: "OrganizationCrmConnections");

            migrationBuilder.DropTable(
                name: "OrganizationInvitations");

            migrationBuilder.DropTable(
                name: "Organizations");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Users_OrganizationId_Id",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_OrganizationId_Login",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_Users_OrganizationId_PartnerId",
                table: "Users");

            migrationBuilder.DropIndex(
                name: "IX_StatusMappings_OrganizationId_AmoPipelineId_AmoStatusId",
                table: "StatusMappings");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_RewardTerms_OrganizationId_Id",
                table: "RewardTerms");

            migrationBuilder.DropIndex(
                name: "IX_RewardTerms_OrganizationId_PartnerId_Service_EffectiveFrom",
                table: "RewardTerms");

            migrationBuilder.DropIndex(
                name: "IX_RewardTerms_OrganizationId_Service_EffectiveFrom",
                table: "RewardTerms");

            migrationBuilder.DropIndex(
                name: "IX_RewardEntries_OrganizationId_PartnerId_LeadId_ReceiptId",
                table: "RewardEntries");

            migrationBuilder.DropIndex(
                name: "IX_RewardEntries_OrganizationId_TermsId",
                table: "RewardEntries");

            migrationBuilder.DropPrimaryKey(
                name: "PK_ProgramSettings",
                table: "ProgramSettings");

            migrationBuilder.DropIndex(
                name: "IX_ProgramOfferings_OrganizationId_Code",
                table: "ProgramOfferings");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_Partners_OrganizationId_Id",
                table: "Partners");

            migrationBuilder.DropIndex(
                name: "IX_Partners_OrganizationId_AmoPartnerIdentifier",
                table: "Partners");

            migrationBuilder.DropIndex(
                name: "IX_Partners_OrganizationId_AmoTag",
                table: "Partners");

            migrationBuilder.DropIndex(
                name: "IX_PartnerQuestions_OrganizationId_PartnerId",
                table: "PartnerQuestions");

            migrationBuilder.DropIndex(
                name: "IX_PartnerNotifications_OrganizationId_PartnerId_EventKey",
                table: "PartnerNotifications");

            migrationBuilder.DropIndex(
                name: "IX_PartnerManagers_OrganizationId_PartnerId",
                table: "PartnerManagers");

            migrationBuilder.DropIndex(
                name: "IX_LeadObservations_OrganizationId_PartnerId",
                table: "LeadObservations");

            migrationBuilder.DropIndex(
                name: "IX_LeadHistoryEvents_OrganizationId_PartnerId",
                table: "LeadHistoryEvents");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeProgress_OrganizationId_MaterialId",
                table: "KnowledgeProgress");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeProgress_OrganizationId_UserId",
                table: "KnowledgeProgress");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_KnowledgeMaterials_OrganizationId_Id",
                table: "KnowledgeMaterials");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeMaterials_OrganizationId_CategoryId",
                table: "KnowledgeMaterials");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeMaterials_OrganizationId_SeedKey",
                table: "KnowledgeMaterials");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeMaterials_OrganizationId_UpdatedByUserId",
                table: "KnowledgeMaterials");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeFavorites_OrganizationId_MaterialId",
                table: "KnowledgeFavorites");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeFavorites_OrganizationId_UserId",
                table: "KnowledgeFavorites");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_KnowledgeCategories_OrganizationId_Id",
                table: "KnowledgeCategories");

            migrationBuilder.DropIndex(
                name: "IX_KnowledgeCategories_OrganizationId_SeedKey",
                table: "KnowledgeCategories");

            migrationBuilder.DropIndex(
                name: "IX_ClientResources_OrganizationId_ShareKey",
                table: "ClientResources");

            migrationBuilder.DropPrimaryKey(
                name: "PK_AmoCrmTokens",
                table: "AmoCrmTokens");

            migrationBuilder.DropIndex(
                name: "IX_AdminAudits_OrganizationId_ActorUserId",
                table: "AdminAudits");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "StatusMappings");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "RewardTerms");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "RewardEntries");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "ProgramSettings");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "ProgramOfferings");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "Partners");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "PartnerQuestions");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "PartnerNotifications");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "PartnerManagers");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "LeadObservations");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "LeadHistoryEvents");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "KnowledgeProgress");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "KnowledgeMaterials");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "KnowledgeFavorites");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "KnowledgeCategories");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "ClientResources");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "AmoCrmTokens");

            migrationBuilder.DropColumn(
                name: "OrganizationId",
                table: "AdminAudits");

            migrationBuilder.AddPrimaryKey(
                name: "PK_ProgramSettings",
                table: "ProgramSettings",
                column: "Id");

            migrationBuilder.AddPrimaryKey(
                name: "PK_AmoCrmTokens",
                table: "AmoCrmTokens",
                column: "Id");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Login",
                table: "Users",
                column: "Login",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Users_PartnerId",
                table: "Users",
                column: "PartnerId");

            migrationBuilder.CreateIndex(
                name: "IX_StatusMappings_AmoPipelineId_AmoStatusId",
                table: "StatusMappings",
                columns: new[] { "AmoPipelineId", "AmoStatusId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RewardTerms_PartnerId_Service_EffectiveFrom",
                table: "RewardTerms",
                columns: new[] { "PartnerId", "Service", "EffectiveFrom" },
                unique: true,
                filter: "\"PartnerId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RewardTerms_Service_EffectiveFrom",
                table: "RewardTerms",
                columns: new[] { "Service", "EffectiveFrom" },
                unique: true,
                filter: "\"PartnerId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RewardEntries_PartnerId_LeadId_ReceiptId",
                table: "RewardEntries",
                columns: new[] { "PartnerId", "LeadId", "ReceiptId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RewardEntries_TermsId",
                table: "RewardEntries",
                column: "TermsId");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramOfferings_Code",
                table: "ProgramOfferings",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Partners_AmoPartnerIdentifier",
                table: "Partners",
                column: "AmoPartnerIdentifier",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Partners_AmoTag",
                table: "Partners",
                column: "AmoTag",
                unique: true,
                filter: "\"AmoTag\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_PartnerNotifications_PartnerId_EventKey",
                table: "PartnerNotifications",
                columns: new[] { "PartnerId", "EventKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PartnerManagers_PartnerId",
                table: "PartnerManagers",
                column: "PartnerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeProgress_MaterialId",
                table: "KnowledgeProgress",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeMaterials_CategoryId",
                table: "KnowledgeMaterials",
                column: "CategoryId");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeMaterials_SeedKey",
                table: "KnowledgeMaterials",
                column: "SeedKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeMaterials_UpdatedByUserId",
                table: "KnowledgeMaterials",
                column: "UpdatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeFavorites_MaterialId",
                table: "KnowledgeFavorites",
                column: "MaterialId");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeCategories_SeedKey",
                table: "KnowledgeCategories",
                column: "SeedKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ClientResources_ShareKey",
                table: "ClientResources",
                column: "ShareKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdminAudits_ActorUserId",
                table: "AdminAudits",
                column: "ActorUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_AdminAudits_Users_ActorUserId",
                table: "AdminAudits",
                column: "ActorUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeFavorites_KnowledgeMaterials_MaterialId",
                table: "KnowledgeFavorites",
                column: "MaterialId",
                principalTable: "KnowledgeMaterials",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeFavorites_Users_UserId",
                table: "KnowledgeFavorites",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeMaterials_KnowledgeCategories_CategoryId",
                table: "KnowledgeMaterials",
                column: "CategoryId",
                principalTable: "KnowledgeCategories",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeMaterials_Users_UpdatedByUserId",
                table: "KnowledgeMaterials",
                column: "UpdatedByUserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeProgress_KnowledgeMaterials_MaterialId",
                table: "KnowledgeProgress",
                column: "MaterialId",
                principalTable: "KnowledgeMaterials",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_KnowledgeProgress_Users_UserId",
                table: "KnowledgeProgress",
                column: "UserId",
                principalTable: "Users",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_LeadHistoryEvents_Partners_PartnerId",
                table: "LeadHistoryEvents",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_LeadObservations_Partners_PartnerId",
                table: "LeadObservations",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PartnerManagers_Partners_PartnerId",
                table: "PartnerManagers",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PartnerNotifications_Partners_PartnerId",
                table: "PartnerNotifications",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_PartnerQuestions_Partners_PartnerId",
                table: "PartnerQuestions",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RewardEntries_Partners_PartnerId",
                table: "RewardEntries",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RewardEntries_RewardTerms_TermsId",
                table: "RewardEntries",
                column: "TermsId",
                principalTable: "RewardTerms",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_RewardTerms_Partners_PartnerId",
                table: "RewardTerms",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Partners_PartnerId",
                table: "Users",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }
    }
}
