using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Modules.Identity.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialIdentitySchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "identity");

            migrationBuilder.CreateTable(
                name: "company",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "text", nullable: false),
                    registration_number = table.Column<string>(type: "text", nullable: false),
                    mobile = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_company", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "customer",
                schema: "identity",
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
                    table.PrimaryKey("pk_customer", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "vehicle",
                schema: "identity",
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
                    table.PrimaryKey("pk_vehicle", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "policy",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    policy_number = table.Column<string>(type: "text", nullable: false),
                    policyholder_customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    policyholder_company_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_policy", x => x.id);
                    table.CheckConstraint("ck_policy_one_policyholder", "num_nonnulls(policyholder_customer_id, policyholder_company_id) = 1");
                    table.ForeignKey(
                        name: "fk_policy_company_policyholder_company_id",
                        column: x => x.policyholder_company_id,
                        principalSchema: "identity",
                        principalTable: "company",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_policy_customer_policyholder_customer_id",
                        column: x => x.policyholder_customer_id,
                        principalSchema: "identity",
                        principalTable: "customer",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "vehicle_owner",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    vehicle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                    company_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_vehicle_owner", x => x.id);
                    table.CheckConstraint("ck_vehicle_owner_one_owner", "num_nonnulls(customer_id, company_id) = 1");
                    table.ForeignKey(
                        name: "fk_vehicle_owner_company_company_id",
                        column: x => x.company_id,
                        principalSchema: "identity",
                        principalTable: "company",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicle_owner_customer_customer_id",
                        column: x => x.customer_id,
                        principalSchema: "identity",
                        principalTable: "customer",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_vehicle_owner_vehicle_vehicle_id",
                        column: x => x.vehicle_id,
                        principalSchema: "identity",
                        principalTable: "vehicle",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "otp_challenge",
                schema: "identity",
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
                    table.PrimaryKey("pk_otp_challenge", x => x.id);
                    table.CheckConstraint("ck_otp_challenge_attempts", "attempts BETWEEN 0 AND 3");
                    table.CheckConstraint("ck_otp_challenge_method", "method IN ('A', 'B')");
                    table.CheckConstraint("ck_otp_challenge_status", "status IN ('pending', 'verified', 'expired', 'cancelled')");
                    table.CheckConstraint("ck_otp_challenge_target", "num_nonnulls(customer_id, policy_id) = 1");
                    table.ForeignKey(
                        name: "fk_otp_challenge_customer_customer_id",
                        column: x => x.customer_id,
                        principalSchema: "identity",
                        principalTable: "customer",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_otp_challenge_policies_policy_id",
                        column: x => x.policy_id,
                        principalSchema: "identity",
                        principalTable: "policy",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "policy_version",
                schema: "identity",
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
                    table.PrimaryKey("pk_policy_version", x => x.id);
                    table.CheckConstraint("ck_policy_version_dates", "end_date >= start_date");
                    table.CheckConstraint("ck_policy_version_insured_value", "insured_value > 0");
                    table.CheckConstraint("ck_policy_version_product_code", "product_code ~ '^[a-z][a-z0-9_]*$'");
                    table.CheckConstraint("ck_policy_version_status", "status IN ('active', 'superseded', 'lapsed')");
                    table.ForeignKey(
                        name: "fk_policy_version_policy_policy_id",
                        column: x => x.policy_id,
                        principalSchema: "identity",
                        principalTable: "policy",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_policy_version_vehicles_vehicle_id",
                        column: x => x.vehicle_id,
                        principalSchema: "identity",
                        principalTable: "vehicle",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "verified_session",
                schema: "identity",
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
                    table.PrimaryKey("pk_verified_session", x => x.id);
                    table.CheckConstraint("ck_verified_session_role", "role IN ('customer-full', 'customer-policy-only')");
                    table.CheckConstraint("ck_verified_session_scope", "(role = 'customer-full' AND customer_id IS NOT NULL AND policy_id IS NULL) OR (role = 'customer-policy-only' AND policy_id IS NOT NULL AND customer_id IS NULL)");
                    table.CheckConstraint("ck_verified_session_verification", "verification_status IN ('verified', 'flagged', 'pending')");
                    table.ForeignKey(
                        name: "fk_verified_session_customer_customer_id",
                        column: x => x.customer_id,
                        principalSchema: "identity",
                        principalTable: "customer",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_verified_session_policy_policy_id",
                        column: x => x.policy_id,
                        principalSchema: "identity",
                        principalTable: "policy",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "policy_version_driver",
                schema: "identity",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    policy_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    customer_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_policy_version_driver", x => x.id);
                    table.ForeignKey(
                        name: "fk_policy_version_driver_customer_customer_id",
                        column: x => x.customer_id,
                        principalSchema: "identity",
                        principalTable: "customer",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_policy_version_driver_policy_version_policy_version_id",
                        column: x => x.policy_version_id,
                        principalSchema: "identity",
                        principalTable: "policy_version",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_company_registration_number",
                schema: "identity",
                table: "company",
                column: "registration_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customer_civil_id",
                schema: "identity",
                table: "customer",
                column: "civil_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_customer_licence_number",
                schema: "identity",
                table: "customer",
                column: "licence_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_otp_challenge_customer_id",
                schema: "identity",
                table: "otp_challenge",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_otp_challenge_mobile_created_at",
                schema: "identity",
                table: "otp_challenge",
                columns: new[] { "mobile", "created_at" });

            migrationBuilder.CreateIndex(
                name: "ix_otp_challenge_policy_id",
                schema: "identity",
                table: "otp_challenge",
                column: "policy_id");

            migrationBuilder.CreateIndex(
                name: "ix_policy_policy_number",
                schema: "identity",
                table: "policy",
                column: "policy_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_policy_policyholder_company_id",
                schema: "identity",
                table: "policy",
                column: "policyholder_company_id");

            migrationBuilder.CreateIndex(
                name: "ix_policy_policyholder_customer_id",
                schema: "identity",
                table: "policy",
                column: "policyholder_customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_policy_version_policy_id_version_number",
                schema: "identity",
                table: "policy_version",
                columns: new[] { "policy_id", "version_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_policy_version_vehicle_id",
                schema: "identity",
                table: "policy_version",
                column: "vehicle_id");

            migrationBuilder.CreateIndex(
                name: "ix_policy_version_driver_customer_id",
                schema: "identity",
                table: "policy_version_driver",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_policy_version_driver_policy_version_id_customer_id",
                schema: "identity",
                table: "policy_version_driver",
                columns: new[] { "policy_version_id", "customer_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_plate_number",
                schema: "identity",
                table: "vehicle",
                column: "plate_number",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_owner_company_id",
                schema: "identity",
                table: "vehicle_owner",
                column: "company_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_owner_customer_id",
                schema: "identity",
                table: "vehicle_owner",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_vehicle_owner_vehicle_id_customer_id_company_id",
                schema: "identity",
                table: "vehicle_owner",
                columns: new[] { "vehicle_id", "customer_id", "company_id" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);

            migrationBuilder.CreateIndex(
                name: "ix_verified_session_customer_id",
                schema: "identity",
                table: "verified_session",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "ix_verified_session_policy_id",
                schema: "identity",
                table: "verified_session",
                column: "policy_id");

            // No two versions of one policy may cover the same day; both dates are included (review on #65).
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS btree_gist;");
            migrationBuilder.Sql("""
                ALTER TABLE identity.policy_version
                    ADD CONSTRAINT ex_policy_version_no_overlap
                    EXCLUDE USING gist (policy_id WITH =, daterange(start_date, end_date, '[]') WITH &&);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE identity.policy_version DROP CONSTRAINT IF EXISTS ex_policy_version_no_overlap;");

            migrationBuilder.DropTable(
                name: "otp_challenge",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "policy_version_driver",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "vehicle_owner",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "verified_session",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "policy_version",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "policy",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "vehicle",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "company",
                schema: "identity");

            migrationBuilder.DropTable(
                name: "customer",
                schema: "identity");
        }
    }
}
