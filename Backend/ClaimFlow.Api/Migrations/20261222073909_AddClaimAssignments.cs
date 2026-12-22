using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddClaimAssignments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "claim_assignments",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_id = table.Column<Guid>(type: "uuid", nullable: false),
                    component_id = table.Column<Guid>(type: "uuid", nullable: true),
                    assigned_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    department_code = table.Column<string>(type: "text", nullable: true),
                    assignment_type = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    assigned_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_assignments", x => x.id);
                    table.CheckConstraint("ck_claim_assignment_type", "(assignment_type = 'Supervisor' AND component_id IS NULL) OR (assignment_type = 'Department' AND component_id IS NOT NULL AND department_code IS NOT NULL)");
                    table.ForeignKey(
                        name: "fk_claim_assignments_claims_claim_id",
                        column: x => x.claim_id,
                        principalTable: "claims",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_claim_assignments_departments_department_code",
                        column: x => x.department_code,
                        principalTable: "departments",
                        principalColumn: "code",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_claim_assignments_staff_users_assigned_user_id",
                        column: x => x.assigned_user_id,
                        principalTable: "staff_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_claim_assignments_assigned_user_id",
                table: "claim_assignments",
                column: "assigned_user_id");

            migrationBuilder.CreateIndex(
                name: "ix_claim_assignments_claim_id",
                table: "claim_assignments",
                column: "claim_id",
                unique: true,
                filter: "assignment_type = 'Supervisor' AND status IN ('Pending', 'Active')");

            migrationBuilder.CreateIndex(
                name: "ix_claim_assignments_component_id",
                table: "claim_assignments",
                column: "component_id",
                unique: true,
                filter: "assignment_type = 'Department' AND status IN ('Pending', 'Active')");

            migrationBuilder.CreateIndex(
                name: "ix_claim_assignments_department_code",
                table: "claim_assignments",
                column: "department_code");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "claim_assignments");
        }
    }
}
