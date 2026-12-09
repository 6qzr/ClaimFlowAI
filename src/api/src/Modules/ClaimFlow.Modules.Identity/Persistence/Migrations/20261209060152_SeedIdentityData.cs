using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ClaimFlow.Modules.Identity.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SeedIdentityData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                schema: "identity",
                table: "company",
                columns: new[] { "id", "mobile", "name", "registration_number" },
                values: new object[] { new Guid("20000000-0000-0000-0000-000000000001"), "92000001", "Oman Logistics LLC", "CR-1000001" });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "customer",
                columns: new[] { "id", "civil_id", "full_name", "licence_expiry", "licence_number", "mobile" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), "10000001", "Ahmed Al Harthy", new DateOnly(2029, 5, 31), "L-100001", "91000001" },
                    { new Guid("10000000-0000-0000-0000-000000000002"), "10000002", "Salim Al Balushi", new DateOnly(2026, 6, 30), "L-100002", "91000002" },
                    { new Guid("10000000-0000-0000-0000-000000000003"), "10000003", "Fatma Al Hinai", new DateOnly(2028, 9, 30), "L-100003", "91000003" },
                    { new Guid("10000000-0000-0000-0000-000000000004"), "10000004", "Khalid Al Rawahi", new DateOnly(2027, 11, 30), "L-100004", "91000004" },
                    { new Guid("10000000-0000-0000-0000-000000000005"), "10000005", "Maryam Al Lawati", new DateOnly(2030, 1, 31), "L-100005", "91000005" }
                });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "vehicle",
                columns: new[] { "id", "make", "model", "plate_number", "registration_expiry", "year" },
                values: new object[,]
                {
                    { new Guid("30000000-0000-0000-0000-000000000001"), "Toyota", "Camry", "1234 AB", new DateOnly(2027, 3, 31), 2021 },
                    { new Guid("30000000-0000-0000-0000-000000000002"), "Nissan", "Patrol", "5678 CD", new DateOnly(2027, 1, 15), 2019 },
                    { new Guid("30000000-0000-0000-0000-000000000003"), "Hyundai", "Accent", "2468 EF", new DateOnly(2026, 9, 30), 2018 },
                    { new Guid("30000000-0000-0000-0000-000000000004"), "Toyota", "Hilux", "1357 GH", new DateOnly(2027, 6, 30), 2022 },
                    { new Guid("30000000-0000-0000-0000-000000000005"), "Kia", "Sportage", "9753 JK", new DateOnly(2027, 2, 28), 2020 }
                });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "policy",
                columns: new[] { "id", "policy_number", "policyholder_company_id", "policyholder_customer_id" },
                values: new object[,]
                {
                    { new Guid("40000000-0000-0000-0000-000000000001"), "AMN-POL-0001", null, new Guid("10000000-0000-0000-0000-000000000001") },
                    { new Guid("40000000-0000-0000-0000-000000000002"), "AMN-POL-0002", null, new Guid("10000000-0000-0000-0000-000000000001") },
                    { new Guid("40000000-0000-0000-0000-000000000003"), "AMN-POL-0003", null, new Guid("10000000-0000-0000-0000-000000000002") },
                    { new Guid("40000000-0000-0000-0000-000000000004"), "AMN-POL-0004", new Guid("20000000-0000-0000-0000-000000000001"), null },
                    { new Guid("40000000-0000-0000-0000-000000000005"), "AMN-POL-0005", null, new Guid("10000000-0000-0000-0000-000000000005") }
                });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "vehicle_owner",
                columns: new[] { "id", "company_id", "customer_id", "vehicle_id" },
                values: new object[,]
                {
                    { new Guid("60000000-0000-0000-0000-000000000001"), null, new Guid("10000000-0000-0000-0000-000000000001"), new Guid("30000000-0000-0000-0000-000000000001") },
                    { new Guid("60000000-0000-0000-0000-000000000002"), null, new Guid("10000000-0000-0000-0000-000000000001"), new Guid("30000000-0000-0000-0000-000000000002") },
                    { new Guid("60000000-0000-0000-0000-000000000003"), null, new Guid("10000000-0000-0000-0000-000000000002"), new Guid("30000000-0000-0000-0000-000000000003") },
                    { new Guid("60000000-0000-0000-0000-000000000004"), new Guid("20000000-0000-0000-0000-000000000001"), null, new Guid("30000000-0000-0000-0000-000000000004") },
                    { new Guid("60000000-0000-0000-0000-000000000005"), null, new Guid("10000000-0000-0000-0000-000000000005"), new Guid("30000000-0000-0000-0000-000000000005") }
                });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "policy_version",
                columns: new[] { "id", "end_date", "insured_value", "policy_id", "product_code", "start_date", "status", "vehicle_id", "version_number" },
                values: new object[,]
                {
                    { new Guid("50000000-0000-0000-0000-000000000001"), new DateOnly(2026, 9, 30), 8000m, new Guid("40000000-0000-0000-0000-000000000001"), "standard", new DateOnly(2026, 7, 1), "superseded", new Guid("30000000-0000-0000-0000-000000000001"), 1 },
                    { new Guid("50000000-0000-0000-0000-000000000002"), new DateOnly(2027, 6, 30), 8000m, new Guid("40000000-0000-0000-0000-000000000001"), "comprehensive", new DateOnly(2026, 10, 1), "active", new Guid("30000000-0000-0000-0000-000000000001"), 2 },
                    { new Guid("50000000-0000-0000-0000-000000000003"), new DateOnly(2027, 2, 28), 12000m, new Guid("40000000-0000-0000-0000-000000000002"), "basic", new DateOnly(2026, 3, 1), "active", new Guid("30000000-0000-0000-0000-000000000002"), 1 },
                    { new Guid("50000000-0000-0000-0000-000000000004"), new DateOnly(2027, 1, 31), 4500m, new Guid("40000000-0000-0000-0000-000000000003"), "standard", new DateOnly(2026, 2, 1), "active", new Guid("30000000-0000-0000-0000-000000000003"), 1 },
                    { new Guid("50000000-0000-0000-0000-000000000005"), new DateOnly(2027, 3, 31), 15000m, new Guid("40000000-0000-0000-0000-000000000004"), "premium", new DateOnly(2026, 4, 1), "active", new Guid("30000000-0000-0000-0000-000000000004"), 1 },
                    { new Guid("50000000-0000-0000-0000-000000000006"), new DateOnly(2025, 12, 31), 9000m, new Guid("40000000-0000-0000-0000-000000000005"), "comprehensive", new DateOnly(2025, 1, 1), "lapsed", new Guid("30000000-0000-0000-0000-000000000005"), 1 }
                });

            migrationBuilder.InsertData(
                schema: "identity",
                table: "policy_version_driver",
                columns: new[] { "id", "customer_id", "policy_version_id" },
                values: new object[,]
                {
                    { new Guid("70000000-0000-0000-0000-000000000001"), new Guid("10000000-0000-0000-0000-000000000003"), new Guid("50000000-0000-0000-0000-000000000005") },
                    { new Guid("70000000-0000-0000-0000-000000000002"), new Guid("10000000-0000-0000-0000-000000000004"), new Guid("50000000-0000-0000-0000-000000000005") }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy_version",
                keyColumn: "id",
                keyValue: new Guid("50000000-0000-0000-0000-000000000001"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy_version",
                keyColumn: "id",
                keyValue: new Guid("50000000-0000-0000-0000-000000000002"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy_version",
                keyColumn: "id",
                keyValue: new Guid("50000000-0000-0000-0000-000000000003"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy_version",
                keyColumn: "id",
                keyValue: new Guid("50000000-0000-0000-0000-000000000004"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy_version",
                keyColumn: "id",
                keyValue: new Guid("50000000-0000-0000-0000-000000000006"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy_version_driver",
                keyColumn: "id",
                keyValue: new Guid("70000000-0000-0000-0000-000000000001"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy_version_driver",
                keyColumn: "id",
                keyValue: new Guid("70000000-0000-0000-0000-000000000002"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "vehicle_owner",
                keyColumn: "id",
                keyValue: new Guid("60000000-0000-0000-0000-000000000001"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "vehicle_owner",
                keyColumn: "id",
                keyValue: new Guid("60000000-0000-0000-0000-000000000002"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "vehicle_owner",
                keyColumn: "id",
                keyValue: new Guid("60000000-0000-0000-0000-000000000003"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "vehicle_owner",
                keyColumn: "id",
                keyValue: new Guid("60000000-0000-0000-0000-000000000004"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "vehicle_owner",
                keyColumn: "id",
                keyValue: new Guid("60000000-0000-0000-0000-000000000005"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "customer",
                keyColumn: "id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000003"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "customer",
                keyColumn: "id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000004"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy",
                keyColumn: "id",
                keyValue: new Guid("40000000-0000-0000-0000-000000000001"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy",
                keyColumn: "id",
                keyValue: new Guid("40000000-0000-0000-0000-000000000002"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy",
                keyColumn: "id",
                keyValue: new Guid("40000000-0000-0000-0000-000000000003"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy",
                keyColumn: "id",
                keyValue: new Guid("40000000-0000-0000-0000-000000000005"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy_version",
                keyColumn: "id",
                keyValue: new Guid("50000000-0000-0000-0000-000000000005"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "vehicle",
                keyColumn: "id",
                keyValue: new Guid("30000000-0000-0000-0000-000000000001"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "vehicle",
                keyColumn: "id",
                keyValue: new Guid("30000000-0000-0000-0000-000000000002"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "vehicle",
                keyColumn: "id",
                keyValue: new Guid("30000000-0000-0000-0000-000000000003"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "vehicle",
                keyColumn: "id",
                keyValue: new Guid("30000000-0000-0000-0000-000000000005"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "customer",
                keyColumn: "id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000001"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "customer",
                keyColumn: "id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000002"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "customer",
                keyColumn: "id",
                keyValue: new Guid("10000000-0000-0000-0000-000000000005"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "policy",
                keyColumn: "id",
                keyValue: new Guid("40000000-0000-0000-0000-000000000004"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "vehicle",
                keyColumn: "id",
                keyValue: new Guid("30000000-0000-0000-0000-000000000004"));

            migrationBuilder.DeleteData(
                schema: "identity",
                table: "company",
                keyColumn: "id",
                keyValue: new Guid("20000000-0000-0000-0000-000000000001"));
        }
    }
}
