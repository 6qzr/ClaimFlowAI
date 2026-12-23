using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddEventClaimLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_notifications_claim_id",
                table: "notifications",
                column: "claim_id");

            migrationBuilder.CreateIndex(
                name: "ix_claim_events_claim_id",
                table: "claim_events",
                column: "claim_id");

            migrationBuilder.AddForeignKey(
                name: "fk_claim_events_claims_claim_id",
                table: "claim_events",
                column: "claim_id",
                principalTable: "claims",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "fk_notifications_claims_claim_id",
                table: "notifications",
                column: "claim_id",
                principalTable: "claims",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_claim_events_claims_claim_id",
                table: "claim_events");

            migrationBuilder.DropForeignKey(
                name: "fk_notifications_claims_claim_id",
                table: "notifications");

            migrationBuilder.DropIndex(
                name: "ix_notifications_claim_id",
                table: "notifications");

            migrationBuilder.DropIndex(
                name: "ix_claim_events_claim_id",
                table: "claim_events");
        }
    }
}
