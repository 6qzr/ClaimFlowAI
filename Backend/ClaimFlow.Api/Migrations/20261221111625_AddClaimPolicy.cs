using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddClaimPolicy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "policy_id",
                table: "claims",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_claims_policy_id",
                table: "claims",
                column: "policy_id");

            migrationBuilder.AddForeignKey(
                name: "fk_claims_policies_policy_id",
                table: "claims",
                column: "policy_id",
                principalTable: "policies",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_claims_policies_policy_id",
                table: "claims");

            migrationBuilder.DropIndex(
                name: "ix_claims_policy_id",
                table: "claims");

            migrationBuilder.DropColumn(
                name: "policy_id",
                table: "claims");
        }
    }
}
