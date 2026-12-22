using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ClaimFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddClaimRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "claim_categories",
                columns: table => new
                {
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_categories", x => x.code);
                });

            migrationBuilder.CreateTable(
                name: "routing_rules",
                columns: table => new
                {
                    code = table.Column<string>(type: "text", nullable: false),
                    department_code = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_routing_rules", x => x.code);
                    table.ForeignKey(
                        name: "fk_routing_rules_departments_department_code",
                        column: x => x.department_code,
                        principalTable: "departments",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "checklist_rules",
                columns: table => new
                {
                    category_code = table.Column<string>(type: "text", nullable: false),
                    document_type_code = table.Column<string>(type: "text", nullable: false),
                    min_files = table.Column<int>(type: "integer", nullable: false),
                    max_files = table.Column<int>(type: "integer", nullable: false),
                    alternative = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_checklist_rules", x => new { x.category_code, x.document_type_code });
                    table.CheckConstraint("ck_checklist_rule_files", "min_files >= 1 AND max_files >= min_files");
                    table.ForeignKey(
                        name: "fk_checklist_rules_claim_categories_category_code",
                        column: x => x.category_code,
                        principalTable: "claim_categories",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "claim_categories",
                columns: new[] { "code", "is_active", "name" },
                values: new object[,]
                {
                    { "fire", true, "Fire" },
                    { "flood", true, "Flood" },
                    { "other_uncertain", true, "Other / uncertain" },
                    { "own_vehicle_damage", true, "Own vehicle damage" },
                    { "roadside_assistance", true, "Roadside assistance" },
                    { "theft", true, "Theft" },
                    { "third_party_damage", true, "Third-party damage" },
                    { "windscreen", true, "Windscreen" }
                });

            migrationBuilder.InsertData(
                table: "routing_rules",
                columns: new[] { "code", "department_code" },
                values: new object[,]
                {
                    { "fire", "vehicle_assessment" },
                    { "flood", "vehicle_assessment" },
                    { "inconsistent_evidence", "special_investigation" },
                    { "other_uncertain", "general_review" },
                    { "own_vehicle_damage", "vehicle_assessment" },
                    { "policy_verification_pending", "general_review" },
                    { "roadside_assistance", "roadside_service" },
                    { "suspicious_evidence", "special_investigation" },
                    { "theft", "special_investigation" },
                    { "third_party_damage", "third_party_review" },
                    { "windscreen", "vehicle_assessment" }
                });

            migrationBuilder.InsertData(
                table: "checklist_rules",
                columns: new[] { "category_code", "document_type_code", "alternative", "max_files", "min_files" },
                values: new object[,]
                {
                    { "fire", "damage_photo", null, 10, 2 },
                    { "fire", "incident_report", null, 1, 1 },
                    { "fire", "vehicle_registration", null, 1, 1 },
                    { "flood", "damage_photo", null, 10, 2 },
                    { "flood", "incident_report", null, 1, 1 },
                    { "flood", "vehicle_registration", null, 1, 1 },
                    { "own_vehicle_damage", "damage_photo", null, 10, 2 },
                    { "own_vehicle_damage", "driving_licence", null, 1, 1 },
                    { "own_vehicle_damage", "police_report", "incident_report", 1, 1 },
                    { "own_vehicle_damage", "vehicle_registration", null, 1, 1 },
                    { "roadside_assistance", "service_receipt", null, 1, 1 },
                    { "roadside_assistance", "vehicle_registration", null, 1, 1 },
                    { "theft", "police_report", null, 1, 1 },
                    { "theft", "vehicle_registration", null, 1, 1 },
                    { "third_party_damage", "damage_photo", null, 10, 2 },
                    { "third_party_damage", "driving_licence", null, 1, 1 },
                    { "third_party_damage", "police_report", "incident_report", 1, 1 },
                    { "third_party_damage", "vehicle_registration", null, 1, 1 },
                    { "windscreen", "damage_photo", null, 10, 2 },
                    { "windscreen", "repair_estimate", null, 1, 1 },
                    { "windscreen", "vehicle_registration", null, 1, 1 }
                });

            migrationBuilder.CreateIndex(
                name: "ix_routing_rules_department_code",
                table: "routing_rules",
                column: "department_code");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "checklist_rules");

            migrationBuilder.DropTable(
                name: "routing_rules");

            migrationBuilder.DropTable(
                name: "claim_categories");
        }
    }
}
