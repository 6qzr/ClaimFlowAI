using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ClaimFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDepartmentsAndStaffUsers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "departments",
                columns: table => new
                {
                    code = table.Column<string>(type: "text", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_departments", x => x.code);
                });

            migrationBuilder.CreateTable(
                name: "staff_users",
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
                    table.PrimaryKey("pk_staff_users", x => x.id);
                    table.ForeignKey(
                        name: "fk_staff_users_departments_department_code",
                        column: x => x.department_code,
                        principalTable: "departments",
                        principalColumn: "code");
                });

            migrationBuilder.InsertData(
                table: "departments",
                columns: new[] { "code", "is_active", "name" },
                values: new object[,]
                {
                    { "general_review", true, "General review" },
                    { "roadside_service", true, "Roadside service" },
                    { "special_investigation", true, "Special investigation" },
                    { "third_party_review", true, "Third-party review" },
                    { "vehicle_assessment", true, "Vehicle assessment" }
                });

            migrationBuilder.CreateIndex(
                name: "ix_staff_users_department_code",
                table: "staff_users",
                column: "department_code");

            migrationBuilder.CreateIndex(
                name: "ix_staff_users_username",
                table: "staff_users",
                column: "username",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "staff_users");

            migrationBuilder.DropTable(
                name: "departments");
        }
    }
}
