using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Modules.Incidents.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class IncidentTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "incidents");

            migrationBuilder.CreateTable(
                name: "incident_draft",
                schema: "incidents",
                columns: table => new
                {
                    claim_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reporter_id = table.Column<Guid>(type: "uuid", nullable: true),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: true),
                    policy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    policy_version_id = table.Column<Guid>(type: "uuid", nullable: true),
                    policy_status = table.Column<string>(type: "text", nullable: true),
                    duplicate_of = table.Column<Guid>(type: "uuid", nullable: true),
                    last_activity_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_incident_draft", x => x.claim_id);
                    table.ForeignKey(
                        name: "fk_incident_draft_claim_claim_id",
                        column: x => x.claim_id,
                        principalSchema: "business",
                        principalTable: "claim",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_incident_draft_claim_duplicate_of",
                        column: x => x.duplicate_of,
                        principalSchema: "business",
                        principalTable: "claim",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "component_suggestion",
                schema: "incidents",
                columns: table => new
                {
                    claim_id = table.Column<Guid>(type: "uuid", nullable: false),
                    category = table.Column<string>(type: "text", nullable: false),
                    confidence = table.Column<double>(type: "double precision", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    uncertainties = table.Column<List<string>>(type: "text[]", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_component_suggestion", x => new { x.claim_id, x.category });
                    table.CheckConstraint("ck_component_suggestion_category", "category ~ '^[a-z][a-z0-9_]*$'");
                    table.CheckConstraint("ck_component_suggestion_confidence", "confidence >= 0 AND confidence <= 1");
                    table.CheckConstraint("ck_component_suggestion_status", "status IN ('Offered', 'BelowThreshold')");
                    table.ForeignKey(
                        name: "fk_component_suggestion_incident_draft_claim_id",
                        column: x => x.claim_id,
                        principalSchema: "incidents",
                        principalTable: "incident_draft",
                        principalColumn: "claim_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "incident_fact",
                schema: "incidents",
                columns: table => new
                {
                    claim_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "text", nullable: true),
                    state = table.Column<string>(type: "text", nullable: false),
                    source = table.Column<string>(type: "text", nullable: false),
                    source_text = table.Column<string>(type: "text", nullable: true),
                    confidence = table.Column<double>(type: "double precision", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_incident_fact", x => new { x.claim_id, x.name });
                    table.CheckConstraint("ck_incident_fact_confidence", "confidence >= 0 AND confidence <= 1");
                    table.CheckConstraint("ck_incident_fact_name", "name ~ '^[a-z][a-z0-9_]*$'");
                    table.CheckConstraint("ck_incident_fact_source", "source IN ('Customer', 'Ai')");
                    table.CheckConstraint("ck_incident_fact_state", "state IN ('Unknown', 'Extracted', 'Confirmed')");
                    table.CheckConstraint("ck_incident_fact_unknown", "(state = 'Unknown') = (value IS NULL)");
                    table.ForeignKey(
                        name: "fk_incident_fact_incident_draft_claim_id",
                        column: x => x.claim_id,
                        principalSchema: "incidents",
                        principalTable: "incident_draft",
                        principalColumn: "claim_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "incident_message",
                schema: "incidents",
                columns: table => new
                {
                    claim_id = table.Column<Guid>(type: "uuid", nullable: false),
                    seq = table.Column<int>(type: "integer", nullable: false),
                    author = table.Column<string>(type: "text", nullable: false),
                    text = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_incident_message", x => new { x.claim_id, x.seq });
                    table.CheckConstraint("ck_incident_message_author", "author IN ('Customer', 'Assistant')");
                    table.CheckConstraint("ck_incident_message_seq", "seq > 0");
                    table.ForeignKey(
                        name: "fk_incident_message_incident_draft_claim_id",
                        column: x => x.claim_id,
                        principalSchema: "incidents",
                        principalTable: "incident_draft",
                        principalColumn: "claim_id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_incident_draft_duplicate_of",
                schema: "incidents",
                table: "incident_draft",
                column: "duplicate_of");

            migrationBuilder.CreateIndex(
                name: "ix_incident_draft_last_activity_at",
                schema: "incidents",
                table: "incident_draft",
                column: "last_activity_at");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "component_suggestion",
                schema: "incidents");

            migrationBuilder.DropTable(
                name: "incident_fact",
                schema: "incidents");

            migrationBuilder.DropTable(
                name: "incident_message",
                schema: "incidents");

            migrationBuilder.DropTable(
                name: "incident_draft",
                schema: "incidents");
        }
    }
}
