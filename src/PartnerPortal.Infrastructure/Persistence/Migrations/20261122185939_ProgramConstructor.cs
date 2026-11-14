using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PartnerPortal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ProgramConstructor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RewardTerms_PartnerId_EffectiveFrom",
                table: "RewardTerms");

            migrationBuilder.AlterColumn<int>(
                name: "PartnerId",
                table: "RewardTerms",
                type: "integer",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "integer");

            migrationBuilder.AddColumn<string>(
                name: "Calculation",
                table: "RewardTerms",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Percent");

            migrationBuilder.AddColumn<decimal>(
                name: "FixedAmount",
                table: "RewardTerms",
                type: "numeric(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "Service",
                table: "RewardTerms",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "Calculation",
                table: "RewardEntries",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Percent");

            migrationBuilder.CreateTable(
                name: "ProgramOfferings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Code = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Audience = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Questions = table.Column<string[]>(type: "text[]", nullable: false),
                    SortOrder = table.Column<int>(type: "integer", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramOfferings", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ProgramSettings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    CompanyName = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    WebsiteUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    SupportUrl = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                    PrimaryColor = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProgramSettings", x => x.Id);
                    table.CheckConstraint("CK_ProgramSettings_Singleton", "\"Id\" = 1");
                });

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

            migrationBuilder.AddCheckConstraint(
                name: "CK_RewardTerms_Calculation",
                table: "RewardTerms",
                sql: "(\"Calculation\" = 'Percent' AND \"Percent\" > 0 AND \"Percent\" <= 100 AND \"FixedAmount\" = 0) OR (\"Calculation\" = 'Fixed' AND \"FixedAmount\" > 0 AND \"Percent\" = 0)");

            migrationBuilder.CreateIndex(
                name: "IX_ProgramOfferings_Code",
                table: "ProgramOfferings",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProgramOfferings");

            migrationBuilder.DropTable(
                name: "ProgramSettings");

            migrationBuilder.DropIndex(
                name: "IX_RewardTerms_PartnerId_Service_EffectiveFrom",
                table: "RewardTerms");

            migrationBuilder.DropIndex(
                name: "IX_RewardTerms_Service_EffectiveFrom",
                table: "RewardTerms");

            migrationBuilder.DropCheckConstraint(
                name: "CK_RewardTerms_Calculation",
                table: "RewardTerms");

            migrationBuilder.DropColumn(
                name: "Calculation",
                table: "RewardTerms");

            migrationBuilder.DropColumn(
                name: "FixedAmount",
                table: "RewardTerms");

            migrationBuilder.DropColumn(
                name: "Service",
                table: "RewardTerms");

            migrationBuilder.DropColumn(
                name: "Calculation",
                table: "RewardEntries");

            migrationBuilder.AlterColumn<int>(
                name: "PartnerId",
                table: "RewardTerms",
                type: "integer",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RewardTerms_PartnerId_EffectiveFrom",
                table: "RewardTerms",
                columns: new[] { "PartnerId", "EffectiveFrom" },
                unique: true);
        }
    }
}
