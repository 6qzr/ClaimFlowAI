using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddClaimVehicle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "vehicle_id",
                table: "claims",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_claims_vehicle_id",
                table: "claims",
                column: "vehicle_id");

            migrationBuilder.AddForeignKey(
                name: "fk_claims_vehicles_vehicle_id",
                table: "claims",
                column: "vehicle_id",
                principalTable: "vehicles",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "fk_claims_vehicles_vehicle_id",
                table: "claims");

            migrationBuilder.DropIndex(
                name: "ix_claims_vehicle_id",
                table: "claims");

            migrationBuilder.DropColumn(
                name: "vehicle_id",
                table: "claims");
        }
    }
}
