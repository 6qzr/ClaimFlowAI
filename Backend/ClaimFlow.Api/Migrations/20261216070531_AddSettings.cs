using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace ClaimFlow.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "admin");

            migrationBuilder.CreateTable(
                name: "setting",
                schema: "admin",
                columns: table => new
                {
                    key = table.Column<string>(type: "text", nullable: false),
                    value = table.Column<string>(type: "text", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_setting", x => x.key);
                });

            migrationBuilder.InsertData(
                schema: "admin",
                table: "setting",
                columns: new[] { "key", "updated_at", "value" },
                values: new object[,]
                {
                    { "calendar.working_days", new DateTimeOffset(new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "sun,mon,tue,wed,thu" },
                    { "classification.min_confidence", new DateTimeOffset(new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "0.6" },
                    { "escalation.review_working_days", new DateTimeOffset(new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "2" },
                    { "escalation.unassigned_working_days", new DateTimeOffset(new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "1" },
                    { "info_request.max_days", new DateTimeOffset(new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "14" },
                    { "info_request.reminder_day", new DateTimeOffset(new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "7" },
                    { "notification.max_retries", new DateTimeOffset(new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "3" },
                    { "upload.allowed_types", new DateTimeOffset(new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "pdf,jpeg,png" },
                    { "upload.max_file_mb", new DateTimeOffset(new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "10" },
                    { "upload.max_files_per_claim", new DateTimeOffset(new DateTime(2026, 12, 16, 0, 0, 0, 0, DateTimeKind.Unspecified), new TimeSpan(0, 0, 0, 0, 0)), "25" }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "setting",
                schema: "admin");
        }
    }
}
