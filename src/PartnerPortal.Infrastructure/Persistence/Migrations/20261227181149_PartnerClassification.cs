using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PartnerPortal.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PartnerClassification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Partners",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string[]>(
                name: "CooperationModels",
                table: "Partners",
                type: "text[]",
                nullable: false,
                defaultValue: new string[0]);

            migrationBuilder.AddColumn<string>(
                name: "PartnerType",
                table: "Partners",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Segment",
                table: "Partners",
                type: "character varying(1)",
                maxLength: 1,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_Partner_Category",
                table: "Partners",
                sql: "\"Category\" IS NULL OR \"Category\" IN ('Regular','Key')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Partner_Models",
                table: "Partners",
                sql: "\"CooperationModels\" <@ ARRAY['Referrals','Products','Resale','Audience']::text[] AND cardinality(\"CooperationModels\") <= 4");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Partner_Segment",
                table: "Partners",
                sql: "\"Segment\" IS NULL OR \"Segment\" IN ('A','B','C','D')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Partner_Type",
                table: "Partners",
                sql: "\"PartnerType\" IS NULL OR \"PartnerType\" IN ('Company','Specialist','Referrer')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Partner_Category",
                table: "Partners");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Partner_Models",
                table: "Partners");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Partner_Segment",
                table: "Partners");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Partner_Type",
                table: "Partners");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Partners");

            migrationBuilder.DropColumn(
                name: "CooperationModels",
                table: "Partners");

            migrationBuilder.DropColumn(
                name: "PartnerType",
                table: "Partners");

            migrationBuilder.DropColumn(
                name: "Segment",
                table: "Partners");
        }
    }
}
