using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ClaimFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:btree_gist", ",,");

            migrationBuilder.CreateTable(
                name: "companies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    registration_number = table.Column<string>(type: "text", nullable: false),
                    mobile = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_companies", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "customers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    full_name = table.Column<string>(type: "text", nullable: false),
                    civil_id = table.Column<string>(type: "text", nullable: false),
                    mobile = table.Column<string>(type: "text", nullable: false),
                    licence_number = table.Column<string>(type: "text", nullable: false),
                    licence_expiry = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_customers", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "vehicles",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    plate_number = table.Column<string>(type: "text", nullable: false),
                    make = table.Column<string>(type: "text", nullable: false),
                    model = table.Column<string>(type: "text", nullable: false),
                    year = table.Column<int>(type: "integer", nullable: false),
                    registration_expiry = table.Column<DateOnly>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicles", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "policies",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    policy_number = table.Column<string>(type: "text", nullable: false),
                    policyholder_customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    policyholder_company_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_policies", x => x.id);
                    table.CheckConstraint("ck_policy_one_policyholder", "(policyholder_customer_id IS NULL) <> (policyholder_company_id IS NULL)");
                    table.ForeignKey(
                        name: "fk_policies_companies_policyholder_company_id",
                        column: x => x.policyholder_company_id,
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_policies_customers_policyholder_customer_id",
                        column: x => x.policyholder_customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "vehicle_owners",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    company_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicle_owners", x => x.id);
                    table.CheckConstraint("ck_vehicle_owner_one_owner", "(customer_id IS NULL) <> (company_id IS NULL)");
                    table.ForeignKey(
                        name: "fk_vehicle_owners_companies_company_id",
                        column: x => x.company_id,
                        principalTable: "companies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicle_owners_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicle_owners_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "otp_challenges",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    method = table.Column<string>(type: "text", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    policy_id = table.Column<Guid>(type: "uuid", nullable: true),
                    mobile = table.Column<string>(type: "text", nullable: false),
                    code_hash = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    attempts = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_otp_challenges", x => x.id);
                    table.CheckConstraint("ck_otp_challenge_attempts", "attempts BETWEEN 0 AND 3");
                    table.CheckConstraint("ck_otp_challenge_method", "method IN ('A', 'B')");
                    table.CheckConstraint("ck_otp_challenge_status", "status IN ('pending', 'verified', 'expired', 'cancelled')");
                    table.CheckConstraint("ck_otp_challenge_target", "(customer_id IS NULL) <> (policy_id IS NULL)");
                    table.ForeignKey(
                        name: "fk_otp_challenges_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_otp_challenges_policies_policy_id",
                        column: x => x.policy_id,
                        principalTable: "policies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "policy_versions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    policy_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version_number = table.Column<int>(type: "integer", nullable: false),
                    start_date = table.Column<DateOnly>(type: "date", nullable: false),
                    end_date = table.Column<DateOnly>(type: "date", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    product_code = table.Column<string>(type: "text", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    insured_value = table.Column<decimal>(type: "numeric(12,3)", precision: 12, scale: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_policy_versions", x => x.id);
                    table.CheckConstraint("ck_policy_version_dates", "end_date >= start_date");
                    table.CheckConstraint("ck_policy_version_status", "status IN ('active', 'superseded', 'lapsed')");
                    table.ForeignKey(
                        name: "fk_policy_versions_policies_policy_id",
                        column: x => x.policy_id,
                        principalTable: "policies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_policy_versions_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalTable: "vehicles",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "verified_sessions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    role = table.Column<string>(type: "text", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    policy_id = table.Column<Guid>(type: "uuid", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    last_activity_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    verification_status = table.Column<string>(type: "text", nullable: false),
                    flags = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_verified_sessions", x => x.id);
                    table.CheckConstraint("ck_verified_session_role", "role IN ('customer-full', 'customer-policy-only')");
                    table.CheckConstraint("ck_verified_session_scope", "(customer_id IS NULL) <> (policy_id IS NULL)");
                    table.CheckConstraint("ck_verified_session_verification", "verification_status IN ('verified', 'flagged', 'pending')");
                    table.ForeignKey(
                        name: "fk_verified_sessions_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_verified_sessions_policies_policy_id",
                        column: x => x.policy_id,
                        principalTable: "policies",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "policy_version_drivers",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    policy_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_policy_version_drivers", x => x.id);
                    table.ForeignKey(
                        name: "fk_policy_version_drivers_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_policy_version_drivers_policy_versions_policy_version_id",
                        column: x => x.policy_version_id,
                        principalTable: "policy_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                table: "companies",
                columns: new[] { "id", "mobile", "name", "registration_number" },
                values: new object[] { new Guid("20000000-0000-0000-0000-000000000001"), "+96824000001", "Oman Logistics LLC", "CR-500001" });

            migrationBuilder.InsertData(
                table: "customers",
                columns: new[] { "id", "civil_id", "full_name", "licence_expiry", "licence_number", "mobile" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), "10000001", "Ahmed Al Balushi", new DateOnly(2028, 5, 1), "LIC-1001", "+96891000001" },
                    { new Guid("10000000-0000-0000-0000-000000000002"), "10000002", "Salim Al Hinai", new DateOnly(2026, 3, 1), "LIC-1002", "+96891000002" },
                    { new Guid("10000000-0000-0000-0000-000000000003"), "10000003", "Fatma Al Rawahi", new DateOnly(2029, 1, 15), "LIC-1003", "+96891000003" },
                    { new Guid("10000000-0000-0000-0000-000000000004"), "10000004", "Khalid Al Amri", new DateOnly(2027, 8, 20), "LIC-1004", "+96891000004" },
                    { new Guid("10000000-0000-0000-0000-000000000005"), "10000005", "Maryam Al Lawati", new DateOnly(2028, 11, 30), "LIC-1005", "+96891000005" }
                });

            migrationBuilder.InsertData(
                table: "vehicles",
                columns: new[] { "id", "make", "model", "plate_number", "registration_expiry", "year" },
                values: new object[,]
                {
                    { new Guid("30000000-0000-0000-0000-000000000001"), "Toyota", "Camry", "1001 A", new DateOnly(2027, 6, 30), 2022 },
                    { new Guid("30000000-0000-0000-0000-000000000002"), "Nissan", "Patrol", "1002 A", new DateOnly(2027, 2, 28), 2020 },
                    { new Guid("30000000-0000-0000-0000-000000000003"), "Hyundai", "Accent", "2001 B", new DateOnly(2026, 5, 1), 2018 },
                    { new Guid("30000000-0000-0000-0000-000000000004"), "Toyota", "Hilux", "3001 C", new DateOnly(2027, 9, 30), 2023 },
                    { new Guid("30000000-0000-0000-0000-000000000005"), "Kia", "Sportage", "4001 D", new DateOnly(2027, 4, 15), 2021 }
                });

            migrationBuilder.InsertData(
                table: "policies",
                columns: new[] { "id", "policy_number", "policyholder_company_id", "policyholder_customer_id" },
                values: new object[,]
                {
                    { new Guid("40000000-0000-0000-0000-000000000001"), "AMN-POL-0001", null, new Guid("10000000-0000-0000-0000-000000000001") },
                    { new Guid("40000000-0000-0000-0000-000000000002"), "AMN-POL-0002", null, new Guid("10000000-0000-0000-0000-000000000002") },
                    { new Guid("40000000-0000-0000-0000-000000000003"), "AMN-POL-0003", null, new Guid("10000000-0000-0000-0000-000000000005") },
                    { new Guid("40000000-0000-0000-0000-000000000004"), "AMN-POL-0004", new Guid("20000000-0000-0000-0000-000000000001"), null },
                    { new Guid("40000000-0000-0000-0000-000000000005"), "AMN-POL-0005", null, new Guid("10000000-0000-0000-0000-000000000001") }
                });

            migrationBuilder.InsertData(
                table: "vehicle_owners",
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
                table: "policy_versions",
                columns: new[] { "id", "end_date", "insured_value", "policy_id", "product_code", "start_date", "status", "vehicle_id", "version_number" },
                values: new object[,]
                {
                    { new Guid("50000000-0000-0000-0000-000000000001"), new DateOnly(2026, 9, 30), 9500.000m, new Guid("40000000-0000-0000-0000-000000000001"), "standard", new DateOnly(2026, 7, 1), "superseded", new Guid("30000000-0000-0000-0000-000000000001"), 1 },
                    { new Guid("50000000-0000-0000-0000-000000000002"), new DateOnly(2027, 6, 30), 9500.000m, new Guid("40000000-0000-0000-0000-000000000001"), "comprehensive", new DateOnly(2026, 10, 1), "active", new Guid("30000000-0000-0000-0000-000000000001"), 2 },
                    { new Guid("50000000-0000-0000-0000-000000000003"), new DateOnly(2026, 12, 31), 2500.000m, new Guid("40000000-0000-0000-0000-000000000002"), "basic", new DateOnly(2026, 1, 1), "active", new Guid("30000000-0000-0000-0000-000000000003"), 1 },
                    { new Guid("50000000-0000-0000-0000-000000000004"), new DateOnly(2027, 5, 31), 7000.000m, new Guid("40000000-0000-0000-0000-000000000003"), "standard", new DateOnly(2026, 6, 1), "active", new Guid("30000000-0000-0000-0000-000000000005"), 1 },
                    { new Guid("50000000-0000-0000-0000-000000000005"), new DateOnly(2027, 2, 28), 14000.000m, new Guid("40000000-0000-0000-0000-000000000004"), "premium", new DateOnly(2026, 3, 1), "active", new Guid("30000000-0000-0000-0000-000000000004"), 1 },
                    { new Guid("50000000-0000-0000-0000-000000000006"), new DateOnly(2025, 12, 31), 6000.000m, new Guid("40000000-0000-0000-0000-000000000005"), "basic", new DateOnly(2025, 1, 1), "lapsed", new Guid("30000000-0000-0000-0000-000000000002"), 1 }
                });

            migrationBuilder.InsertData(
                table: "policy_version_drivers",
                columns: new[] { "id", "customer_id", "policy_version_id" },
                values: new object[,]
                {
                    { new Guid("70000000-0000-0000-0000-000000000001"), new Guid("10000000-0000-0000-0000-000000000003"), new Guid("50000000-0000-0000-0000-000000000005") },
                    { new Guid("70000000-0000-0000-0000-000000000002"), new Guid("10000000-0000-0000-0000-000000000004"), new Guid("50000000-0000-0000-0000-000000000005") }
                });

            migrationBuilder.CreateIndex(
                name: "ix_companies_registration_number",
                table: "companies",
                column: "registration_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customers_civil_id",
                table: "customers",
                column: "civil_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customers_licence_number",
                table: "customers",
                column: "licence_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_otp_challenges_customer_id",
                table: "otp_challenges",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_otp_challenges_mobile_created_at",
                table: "otp_challenges",
                columns: new[] { "mobile", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_otp_challenges_policy_id",
                table: "otp_challenges",
                column: "policy_id");

            migrationBuilder.CreateIndex(
                name: "ix_policies_policy_number",
                table: "policies",
                column: "policy_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_policies_policyholder_company_id",
                table: "policies",
                column: "policyholder_company_id");

            migrationBuilder.CreateIndex(
                name: "ix_policies_policyholder_customer_id",
                table: "policies",
                column: "policyholder_customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_policy_version_drivers_customer_id",
                table: "policy_version_drivers",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_policy_version_drivers_policy_version_id_customer_id",
                table: "policy_version_drivers",
                columns: new[] { "policy_version_id", "customer_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_policy_versions_policy_id_version_number",
                table: "policy_versions",
                columns: new[] { "policy_id", "version_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_policy_versions_vehicle_id",
                table: "policy_versions",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_owners_company_id",
                table: "vehicle_owners",
                column: "company_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_owners_customer_id",
                table: "vehicle_owners",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_owners_vehicle_id_customer_id_company_id",
                table: "vehicle_owners",
                columns: new[] { "vehicle_id", "customer_id", "company_id" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_vehicles_plate_number",
                table: "vehicles",
                column: "plate_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_verified_sessions_customer_id",
                table: "verified_sessions",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_verified_sessions_policy_id",
                table: "verified_sessions",
                column: "policy_id");

            // Written by hand (EF can't generate it): two versions of the same policy
            // may not cover the same day (BR-POL-01). '[]' means both dates are included,
            // so the next version starts the day after the previous one ends.
            migrationBuilder.Sql(
                "ALTER TABLE policy_versions ADD CONSTRAINT ex_policy_version_no_overlap " +
                "EXCLUDE USING gist (policy_id WITH =, daterange(start_date, end_date, '[]') WITH &&);");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE policy_versions DROP CONSTRAINT ex_policy_version_no_overlap;");

            migrationBuilder.DropTable(
                name: "otp_challenges");

            migrationBuilder.DropTable(
                name: "policy_version_drivers");

            migrationBuilder.DropTable(
                name: "vehicle_owners");

            migrationBuilder.DropTable(
                name: "verified_sessions");

            migrationBuilder.DropTable(
                name: "policy_versions");

            migrationBuilder.DropTable(
                name: "policies");

            migrationBuilder.DropTable(
                name: "vehicles");

            migrationBuilder.DropTable(
                name: "companies");

            migrationBuilder.DropTable(
                name: "customers");

            migrationBuilder.AlterDatabase()
                .OldAnnotation("Npgsql:PostgresExtension:btree_gist", ",,");
        }
    }
}
