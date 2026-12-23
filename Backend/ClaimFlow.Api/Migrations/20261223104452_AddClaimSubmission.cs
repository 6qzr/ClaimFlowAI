using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddClaimSubmission : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateSequence(
                name: "claim_reference_seq");

            migrationBuilder.AddColumn<string>(
                name: "reference",
                table: "claims",
                type: "text",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "claim_submissions",
                columns: table => new
                {
                    claim_id = table.Column<Guid>(type: "uuid", nullable: false),
                    exception_requested = table.Column<bool>(type: "boolean", nullable: false),
                    exception_reason = table.Column<string>(type: "text", nullable: true),
                    submitted_by = table.Column<string>(type: "text", nullable: false),
                    submitted_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_submissions", x => x.claim_id);
                    table.ForeignKey(
                        name: "fk_claim_submissions_claims_claim_id",
                        column: x => x.claim_id,
                        principalTable: "claims",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_claims_reference",
                table: "claims",
                column: "reference",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "claim_submissions");

            migrationBuilder.DropIndex(
                name: "ix_claims_reference",
                table: "claims");

            migrationBuilder.DropColumn(
                name: "reference",
                table: "claims");

            migrationBuilder.DropSequence(
                name: "claim_reference_seq");
        }
    }
}
