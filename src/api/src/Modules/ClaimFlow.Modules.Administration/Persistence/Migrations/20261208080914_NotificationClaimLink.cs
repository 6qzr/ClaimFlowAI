using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Modules.Administration.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class NotificationClaimLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_notification_claim_id",
                schema: "admin",
                table: "notification",
                column: "claim_id");

            migrationBuilder.AddForeignKey(
                name: "fk_notification_claim_claim_id",
                schema: "admin",
                table: "notification",
                column: "claim_id",
                principalSchema: "business",
                principalTable: "claim",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_notification_claim_claim_id",
                schema: "admin",
                table: "notification");

            migrationBuilder.DropIndex(
                name: "ix_notification_claim_id",
                schema: "admin",
                table: "notification");
        }
    }
}
