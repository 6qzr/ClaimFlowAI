using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ClaimFlow.Modules.Administration.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "admin");

            migrationBuilder.CreateTable(
                name: "claim_category",
                schema: "admin",
                columns: table => new
                {
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_category", x => x.code);
                    table.CheckConstraint("ck_claim_category_code", "code ~ '^[a-z][a-z0-9_]*$'");
                });

            migrationBuilder.CreateTable(
                name: "department",
                schema: "admin",
                columns: table => new
                {
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_department", x => x.code);
                    table.CheckConstraint("ck_department_code", "code ~ '^[a-z][a-z0-9_]*$'");
                });

            migrationBuilder.CreateTable(
                name: "document_type",
                schema: "admin",
                columns: table => new
                {
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_type", x => x.code);
                    table.CheckConstraint("ck_document_type_code", "code ~ '^[a-z][a-z0-9_]*$'");
                });

            migrationBuilder.CreateTable(
                name: "notification",
                schema: "admin",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "text", nullable: false),
                    claim_id = table.Column<Guid>(type: "uuid", nullable: false),
                    recipient_id = table.Column<string>(type: "text", nullable: false),
                    title = table.Column<string>(type: "text", nullable: false),
                    body = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    read_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_notification", x => x.id);
                    table.CheckConstraint("ck_notification_status", "status IN ('pending', 'delivered', 'failed')");
                });

            migrationBuilder.CreateTable(
                name: "product",
                schema: "admin",
                columns: table => new
                {
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_product", x => x.code);
                    table.CheckConstraint("ck_product_code", "code ~ '^[a-z][a-z0-9_]*$'");
                });

            migrationBuilder.CreateTable(
                name: "setting",
                schema: "admin",
                columns: table => new
                {
                    key = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    updated_by = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_setting", x => x.key);
                });

            migrationBuilder.CreateTable(
                name: "routing_rule",
                schema: "admin",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    category_code = table.Column<string>(type: "text", nullable: true),
                    flag = table.Column<string>(type: "text", nullable: true),
                    department_code = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_routing_rule", x => x.id);
                    table.CheckConstraint("ck_routing_rule_target", "num_nonnulls(category_code, flag) = 1");
                    table.ForeignKey(
                        name: "fk_routing_rule_claim_category_category_code",
                        column: x => x.category_code,
                        principalSchema: "admin",
                        principalTable: "claim_category",
                        principalColumn: "code");
                    table.ForeignKey(
                        name: "fk_routing_rule_department_department_code",
                        column: x => x.department_code,
                        principalSchema: "admin",
                        principalTable: "department",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "staff_user",
                schema: "admin",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    username = table.Column<string>(type: "text", nullable: false),
                    display_name = table.Column<string>(type: "text", nullable: false),
                    role = table.Column<string>(type: "text", nullable: false),
                    department_code = table.Column<string>(type: "text", nullable: true),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_staff_user", x => x.id);
                    table.CheckConstraint("ck_staff_user_department", "(role = 'department-officer') = (department_code IS NOT NULL)");
                    table.CheckConstraint("ck_staff_user_role", "role IN ('supervisor', 'senior-supervisor', 'department-officer', 'administrator', 'management-viewer')");
                    table.ForeignKey(
                        name: "fk_staff_user_department_department_code",
                        column: x => x.department_code,
                        principalSchema: "admin",
                        principalTable: "department",
                        principalColumn: "code");
                });

            migrationBuilder.CreateTable(
                name: "document_rule",
                schema: "admin",
                columns: table => new
                {
                    category_code = table.Column<string>(type: "text", nullable: false),
                    document_type_code = table.Column<string>(type: "text", nullable: false),
                    min_files = table.Column<int>(type: "integer", nullable: false),
                    max_files = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_rule", x => new { x.category_code, x.document_type_code });
                    table.CheckConstraint("ck_document_rule_files", "min_files > 0 AND min_files <= max_files");
                    table.ForeignKey(
                        name: "fk_document_rule_claim_category_category_code",
                        column: x => x.category_code,
                        principalSchema: "admin",
                        principalTable: "claim_category",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_document_rule_document_type_document_type_code",
                        column: x => x.document_type_code,
                        principalSchema: "admin",
                        principalTable: "document_type",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "delivery_attempt",
                schema: "admin",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    notification_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attempt_no = table.Column<int>(type: "integer", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    error_code = table.Column<string>(type: "text", nullable: true),
                    attempted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_delivery_attempt", x => x.id);
                    table.CheckConstraint("ck_delivery_attempt_attempt_no", "attempt_no >= 1");
                    table.CheckConstraint("ck_delivery_attempt_outcome", "outcome IN ('delivered', 'failed')");
                    table.ForeignKey(
                        name: "fk_delivery_attempt_notifications_notification_id",
                        column: x => x.notification_id,
                        principalSchema: "admin",
                        principalTable: "notification",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "admin",
                table: "claim_category",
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
                schema: "admin",
                table: "department",
                columns: new[] { "code", "is_active", "name" },
                values: new object[,]
                {
                    { "general_review", true, "General review" },
                    { "roadside_service", true, "Roadside service" },
                    { "special_investigation", true, "Special investigation" },
                    { "third_party_review", true, "Third-party review" },
                    { "vehicle_assessment", true, "Vehicle assessment" }
                });

            migrationBuilder.InsertData(
                schema: "admin",
                table: "document_type",
                columns: new[] { "code", "name" },
                values: new object[,]
                {
                    { "damage_photo", "Damage photograph" },
                    { "driving_licence", "Driving licence" },
                    { "incident_or_police_report", "Incident or police report" },
                    { "incident_report", "Incident report" },
                    { "police_report", "Police report" },
                    { "repair_estimate", "Repair estimate" },
                    { "service_receipt", "Service receipt" },
                    { "vehicle_registration", "Vehicle registration" }
                });

            migrationBuilder.InsertData(
                schema: "admin",
                table: "product",
                columns: new[] { "code", "is_active", "name" },
                values: new object[,]
                {
                    { "basic", true, "Basic" },
                    { "comprehensive", true, "Comprehensive" },
                    { "premium", true, "Premium" },
                    { "standard", true, "Standard" }
                });

            migrationBuilder.InsertData(
                schema: "admin",
                table: "setting",
                columns: new[] { "key", "updated_at", "updated_by", "value" },
                values: new object[,]
                {
                    { "calendar.working_days", null, null, "sun,mon,tue,wed,thu" },
                    { "classification.min_confidence", null, null, "0.6" },
                    { "escalation.review_working_days", null, null, "2" },
                    { "escalation.unassigned_working_days", null, null, "1" },
                    { "info_request.max_days", null, null, "14" },
                    { "info_request.reminder_day", null, null, "7" },
                    { "notification.max_retries", null, null, "3" },
                    { "upload.allowed_types", null, null, "pdf,jpeg,png" },
                    { "upload.max_file_mb", null, null, "10" },
                    { "upload.max_files_per_claim", null, null, "25" }
                });

            migrationBuilder.InsertData(
                schema: "admin",
                table: "document_rule",
                columns: new[] { "category_code", "document_type_code", "max_files", "min_files" },
                values: new object[,]
                {
                    { "fire", "damage_photo", 10, 2 },
                    { "fire", "incident_report", 1, 1 },
                    { "fire", "vehicle_registration", 1, 1 },
                    { "flood", "damage_photo", 10, 2 },
                    { "flood", "incident_report", 1, 1 },
                    { "flood", "vehicle_registration", 1, 1 },
                    { "own_vehicle_damage", "damage_photo", 10, 2 },
                    { "own_vehicle_damage", "driving_licence", 1, 1 },
                    { "own_vehicle_damage", "incident_or_police_report", 1, 1 },
                    { "own_vehicle_damage", "vehicle_registration", 1, 1 },
                    { "roadside_assistance", "service_receipt", 1, 1 },
                    { "roadside_assistance", "vehicle_registration", 1, 1 },
                    { "theft", "police_report", 1, 1 },
                    { "theft", "vehicle_registration", 1, 1 },
                    { "third_party_damage", "damage_photo", 10, 2 },
                    { "third_party_damage", "driving_licence", 1, 1 },
                    { "third_party_damage", "incident_or_police_report", 1, 1 },
                    { "third_party_damage", "vehicle_registration", 1, 1 },
                    { "windscreen", "damage_photo", 10, 2 },
                    { "windscreen", "repair_estimate", 1, 1 },
                    { "windscreen", "vehicle_registration", 1, 1 }
                });

            migrationBuilder.InsertData(
                schema: "admin",
                table: "routing_rule",
                columns: new[] { "id", "category_code", "department_code", "flag" },
                values: new object[,]
                {
                    { new Guid("00000001-0000-0000-0000-000000000000"), "own_vehicle_damage", "vehicle_assessment", null },
                    { new Guid("00000002-0000-0000-0000-000000000000"), "windscreen", "vehicle_assessment", null },
                    { new Guid("00000003-0000-0000-0000-000000000000"), "fire", "vehicle_assessment", null },
                    { new Guid("00000004-0000-0000-0000-000000000000"), "flood", "vehicle_assessment", null },
                    { new Guid("00000005-0000-0000-0000-000000000000"), "third_party_damage", "third_party_review", null },
                    { new Guid("00000006-0000-0000-0000-000000000000"), "theft", "special_investigation", null },
                    { new Guid("00000007-0000-0000-0000-000000000000"), "roadside_assistance", "roadside_service", null },
                    { new Guid("00000008-0000-0000-0000-000000000000"), "other_uncertain", "general_review", null },
                    { new Guid("00000009-0000-0000-0000-000000000000"), null, "special_investigation", "suspicious_evidence" },
                    { new Guid("0000000a-0000-0000-0000-000000000000"), null, "general_review", "policy_verification_pending" },
                    { new Guid("0000000b-0000-0000-0000-000000000000"), null, "special_investigation", "inconsistent_evidence" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_delivery_attempt_notification_id_attempt_no",
                schema: "admin",
                table: "delivery_attempt",
                columns: new[] { "notification_id", "attempt_no" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_document_rule_document_type_code",
                schema: "admin",
                table: "document_rule",
                column: "document_type_code");

            migrationBuilder.CreateIndex(
                name: "ix_notification_event_id_recipient_id",
                schema: "admin",
                table: "notification",
                columns: new[] { "event_id", "recipient_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_notification_recipient_id_created_at",
                schema: "admin",
                table: "notification",
                columns: new[] { "recipient_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_routing_rule_category_code",
                schema: "admin",
                table: "routing_rule",
                column: "category_code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_routing_rule_department_code",
                schema: "admin",
                table: "routing_rule",
                column: "department_code");

            migrationBuilder.CreateIndex(
                name: "ix_routing_rule_flag",
                schema: "admin",
                table: "routing_rule",
                column: "flag",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_staff_user_department_code",
                schema: "admin",
                table: "staff_user",
                column: "department_code");

            migrationBuilder.CreateIndex(
                name: "ix_staff_user_username",
                schema: "admin",
                table: "staff_user",
                column: "username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "delivery_attempt",
                schema: "admin");

            migrationBuilder.DropTable(
                name: "document_rule",
                schema: "admin");

            migrationBuilder.DropTable(
                name: "product",
                schema: "admin");

            migrationBuilder.DropTable(
                name: "routing_rule",
                schema: "admin");

            migrationBuilder.DropTable(
                name: "setting",
                schema: "admin");

            migrationBuilder.DropTable(
                name: "staff_user",
                schema: "admin");

            migrationBuilder.DropTable(
                name: "notification",
                schema: "admin");

            migrationBuilder.DropTable(
                name: "document_type",
                schema: "admin");

            migrationBuilder.DropTable(
                name: "claim_category",
                schema: "admin");

            migrationBuilder.DropTable(
                name: "department",
                schema: "admin");
        }
    }
}
