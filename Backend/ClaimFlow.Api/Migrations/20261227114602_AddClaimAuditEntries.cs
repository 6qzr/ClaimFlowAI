using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddClaimAuditEntries : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "claim_audit_entries",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_id = table.Column<Guid>(type: "uuid", nullable: false),
                    component_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_staff_id = table.Column<Guid>(type: "uuid", nullable: false),
                    actor_role = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    action = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    previous_claim_status = table.Column<string>(type: "text", nullable: false),
                    new_claim_status = table.Column<string>(type: "text", nullable: false),
                    previous_component_status = table.Column<string>(type: "text", nullable: true),
                    new_component_status = table.Column<string>(type: "text", nullable: true),
                    reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    correlation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_audit_entries", x => x.id);
                    table.ForeignKey(
                        name: "fk_claim_audit_entries_claim_components_component_id",
                        column: x => x.component_id,
                        principalTable: "claim_components",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_claim_audit_entries_claims_claim_id",
                        column: x => x.claim_id,
                        principalTable: "claims",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_claim_audit_entries_staff_users_actor_staff_id",
                        column: x => x.actor_staff_id,
                        principalTable: "staff_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_claim_audit_entries_actor_staff_id",
                table: "claim_audit_entries",
                column: "actor_staff_id");

            migrationBuilder.CreateIndex(
                name: "ix_claim_audit_entries_claim_id_created_at",
                table: "claim_audit_entries",
                columns: new[] { "claim_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_claim_audit_entries_component_id",
                table: "claim_audit_entries",
                column: "component_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "claim_audit_entries");
        }
    }
}
