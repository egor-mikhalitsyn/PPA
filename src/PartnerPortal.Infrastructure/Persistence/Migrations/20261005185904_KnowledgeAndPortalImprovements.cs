using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PartnerPortal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class KnowledgeAndPortalImprovements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_StatusMappings_AmoStatusId",
                table: "StatusMappings");

            migrationBuilder.AddColumn<int>(
                name: "SessionVersion",
                table: "Users",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "AmoPipelineId",
                table: "StatusMappings",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "StatusMappings",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<int>(
                name: "SortOrder",
                table: "StatusMappings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql("""
                UPDATE "StatusMappings" SET "Category" = CASE "AmoStatusId" WHEN 142 THEN 'Won' WHEN 143 THEN 'Lost' ELSE 'Active' END,
                "SortOrder" = CASE "AmoStatusId" WHEN 1001 THEN 0 WHEN 1002 THEN 10 WHEN 1003 THEN 20 WHEN 142 THEN 30 WHEN 143 THEN 40 ELSE 50 END;
                """);

            migrationBuilder.CreateTable(
                name: "AdminAudits",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    ActorUserId = table.Column<int>(type: "integer", nullable: true),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    TargetType = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    TargetId = table.Column<int>(type: "integer", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdminAudits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdminAudits_Users_ActorUserId",
                        column: x => x.ActorUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "KnowledgeCategories",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SeedKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeCategories", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "KnowledgeMaterials",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    SeedKey = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CategoryId = table.Column<int>(type: "integer", nullable: false),
                    Title = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Summary = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Body = table.Column<string>(type: "text", nullable: false),
                    Kind = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Service = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Scenario = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Tags = table.Column<string[]>(type: "text[]", nullable: false),
                    ShortScript = table.Column<string>(type: "text", nullable: true),
                    LongScript = table.Column<string>(type: "text", nullable: true),
                    SourceUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsPublished = table.Column<bool>(type: "boolean", nullable: false),
                    IsStartHere = table.Column<bool>(type: "boolean", nullable: false),
                    UpdatedByUserId = table.Column<int>(type: "integer", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeMaterials", x => x.Id);
                    table.ForeignKey(
                        name: "FK_KnowledgeMaterials_KnowledgeCategories_CategoryId",
                        column: x => x.CategoryId,
                        principalTable: "KnowledgeCategories",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_KnowledgeMaterials_Users_UpdatedByUserId",
                        column: x => x.UpdatedByUserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "KnowledgeFavorites",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "integer", nullable: false),
                    MaterialId = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeFavorites", x => new { x.UserId, x.MaterialId });
                    table.ForeignKey(
                        name: "FK_KnowledgeFavorites_KnowledgeMaterials_MaterialId",
                        column: x => x.MaterialId,
                        principalTable: "KnowledgeMaterials",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_KnowledgeFavorites_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_StatusMappings_AmoPipelineId_AmoStatusId",
                table: "StatusMappings",
                columns: new[] { "AmoPipelineId", "AmoStatusId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AdminAudits_ActorUserId",
                table: "AdminAudits",
                column: "ActorUserId");

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeCategories_SeedKey",
                table: "KnowledgeCategories",
                column: "SeedKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeFavorites_MaterialId",
                table: "KnowledgeFavorites",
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdminAudits");

            migrationBuilder.DropTable(
                name: "KnowledgeFavorites");

            migrationBuilder.DropTable(
                name: "KnowledgeMaterials");

            migrationBuilder.DropTable(
                name: "KnowledgeCategories");

            migrationBuilder.DropIndex(
                name: "IX_StatusMappings_AmoPipelineId_AmoStatusId",
                table: "StatusMappings");

            migrationBuilder.DropColumn(
                name: "SessionVersion",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "AmoPipelineId",
                table: "StatusMappings");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "StatusMappings");

            migrationBuilder.DropColumn(
                name: "SortOrder",
                table: "StatusMappings");

            migrationBuilder.CreateIndex(
                name: "IX_StatusMappings_AmoStatusId",
                table: "StatusMappings",
                column: "AmoStatusId",
                unique: true);
        }
    }
}
