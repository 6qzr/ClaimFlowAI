using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.SharedKernel.Business.Migrations
{
    /// <inheritdoc />
    public partial class InitialBusinessSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "business");

            migrationBuilder.CreateTable(
                name: "claim",
                schema: "business",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    reference = table.Column<string>(type: "text", nullable: true),
                    status = table.Column<string>(type: "text", nullable: false),
                    awaiting_from = table.Column<string>(type: "text", nullable: true),
                    policy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim", x => x.id);
                    table.CheckConstraint("ck_claim_awaiting_from", "(status = 'AwaitingInformation') = (awaiting_from IS NOT NULL)");
                    table.CheckConstraint("ck_claim_reference", "reference ~ '^AMN-[0-9]{4}-[0-9]{6}$'");
                    table.CheckConstraint("ck_claim_status", "status IN ('Draft', 'DocumentsPending', 'Received', 'SupervisorReview', 'DepartmentalProcessing', 'AwaitingInformation', 'Resolved', 'Closed')");
                });

            migrationBuilder.CreateTable(
                name: "idempotency_record",
                schema: "business",
                columns: table => new
                {
                    caller = table.Column<string>(type: "text", nullable: false),
                    key = table.Column<string>(type: "text", nullable: false),
                    endpoint = table.Column<string>(type: "text", nullable: false),
                    request_hash = table.Column<string>(type: "text", nullable: false),
                    status_code = table.Column<int>(type: "integer", nullable: false),
                    response_body = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_idempotency_record", x => new { x.caller, x.key });
                });

            migrationBuilder.CreateTable(
                name: "outbox_event",
                schema: "business",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    claim_id = table.Column<Guid>(type: "uuid", nullable: true),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    schema_version = table.Column<int>(type: "integer", nullable: false),
                    payload = table.Column<string>(type: "jsonb", nullable: false),
                    published_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    next_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    last_error = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_event", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "processed_event",
                schema: "business",
                columns: table => new
                {
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    consumer = table.Column<string>(type: "text", nullable: false),
                    processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_processed_event", x => new { x.event_id, x.consumer });
                });

            migrationBuilder.CreateTable(
                name: "claim_component",
                schema: "business",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_id = table.Column<Guid>(type: "uuid", nullable: false),
                    category_code = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    awaiting_from = table.Column<string>(type: "text", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_component", x => x.id);
                    table.CheckConstraint("ck_claim_component_awaiting_from", "(status = 'AwaitingInformation') = (awaiting_from IS NOT NULL)");
                    table.CheckConstraint("ck_claim_component_status", "status IN ('PendingRouting', 'InDepartment', 'AwaitingInformation', 'Approved', 'Rejected', 'Closed')");
                    table.ForeignKey(
                        name: "fk_claim_component_claims_claim_id",
                        column: x => x.claim_id,
                        principalSchema: "business",
                        principalTable: "claim",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "claim_audit_entry",
                schema: "business",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_id = table.Column<Guid>(type: "uuid", nullable: false),
                    component_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_id = table.Column<string>(type: "text", nullable: true),
                    actor_role = table.Column<string>(type: "text", nullable: false),
                    from_status = table.Column<string>(type: "text", nullable: false),
                    to_status = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_audit_entry", x => x.id);
                    table.ForeignKey(
                        name: "fk_claim_audit_entry_claim_components_component_id",
                        column: x => x.component_id,
                        principalSchema: "business",
                        principalTable: "claim_component",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_claim_audit_entry_claims_claim_id",
                        column: x => x.claim_id,
                        principalSchema: "business",
                        principalTable: "claim",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_claim_customer_id",
                schema: "business",
                table: "claim",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_claim_policy_id",
                schema: "business",
                table: "claim",
                column: "policy_id");

            migrationBuilder.CreateIndex(
                name: "ix_claim_reference",
                schema: "business",
                table: "claim",
                column: "reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_claim_audit_entry_claim_id_occurred_at",
                schema: "business",
                table: "claim_audit_entry",
                columns: new[] { "claim_id", "occurred_at" });

            migrationBuilder.CreateIndex(
                name: "ix_claim_audit_entry_component_id",
                schema: "business",
                table: "claim_audit_entry",
                column: "component_id");

            migrationBuilder.CreateIndex(
                name: "ix_claim_component_claim_id_category_code",
                schema: "business",
                table: "claim_component",
                columns: new[] { "claim_id", "category_code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_idempotency_record_expires_at",
                schema: "business",
                table: "idempotency_record",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "ix_outbox_event_next_attempt_at",
                schema: "business",
                table: "outbox_event",
                column: "next_attempt_at",
                filter: "published_at IS NULL");

            // claim-lifecycle: audit entries are append-only. Hand-written, not generated.
            migrationBuilder.Sql("""
                CREATE FUNCTION business.reject_audit_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'claim_audit_entry is append-only' USING ERRCODE = 'insufficient_privilege';
                END $$;
                CREATE TRIGGER claim_audit_entry_append_only
                    BEFORE UPDATE OR DELETE ON business.claim_audit_entry
                    FOR EACH ROW EXECUTE FUNCTION business.reject_audit_change();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER claim_audit_entry_append_only ON business.claim_audit_entry;
                DROP FUNCTION business.reject_audit_change();
                """);

            migrationBuilder.DropTable(
                name: "claim_audit_entry",
                schema: "business");

            migrationBuilder.DropTable(
                name: "idempotency_record",
                schema: "business");

            migrationBuilder.DropTable(
                name: "outbox_event",
                schema: "business");

            migrationBuilder.DropTable(
                name: "processed_event",
                schema: "business");

            migrationBuilder.DropTable(
                name: "claim_component",
                schema: "business");

            migrationBuilder.DropTable(
                name: "claim",
                schema: "business");
        }
    }
}
