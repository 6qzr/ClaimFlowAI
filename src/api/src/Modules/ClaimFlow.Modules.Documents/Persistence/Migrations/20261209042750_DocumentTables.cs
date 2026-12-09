using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Modules.Documents.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DocumentTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "documents");

            migrationBuilder.CreateTable(
                name: "checklist_item",
                schema: "documents",
                columns: table => new
                {
                    claim_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_type = table.Column<string>(type: "text", nullable: false),
                    required_by = table.Column<List<string>>(type: "text[]", nullable: false),
                    min_files = table.Column<int>(type: "integer", nullable: false),
                    max_files = table.Column<int>(type: "integer", nullable: false),
                    mandatory = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_checklist_item", x => new { x.claim_id, x.document_type });
                    table.CheckConstraint("ck_checklist_item_document_type", "document_type ~ '^[a-z][a-z0-9_]*$'");
                    table.CheckConstraint("ck_checklist_item_files", "min_files >= 0 AND max_files >= 1 AND max_files >= min_files");
                    table.ForeignKey(
                        name: "fk_checklist_item_claim_claim_id",
                        column: x => x.claim_id,
                        principalSchema: "business",
                        principalTable: "claim",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "claim_submission",
                schema: "documents",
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
                    table.PrimaryKey("pk_claim_submission", x => x.claim_id);
                    table.CheckConstraint("ck_claim_submission_exception", "exception_requested OR exception_reason IS NULL");
                    table.ForeignKey(
                        name: "fk_claim_submission_claim_claim_id",
                        column: x => x.claim_id,
                        principalSchema: "business",
                        principalTable: "claim",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "claim_document",
                schema: "documents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    claim_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_type = table.Column<string>(type: "text", nullable: false),
                    current_version = table.Column<int>(type: "integer", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: false),
                    flags = table.Column<List<string>>(type: "text[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_claim_document", x => x.id);
                    table.CheckConstraint("ck_claim_document_current_version", "current_version >= 1");
                    table.CheckConstraint("ck_claim_document_reason", "length(btrim(reason)) > 0");
                    table.CheckConstraint("ck_claim_document_status", "status IN ('AcceptedForIntake', 'NeedsReplacement', 'MissingInformation', 'ManualVerificationPending')");
                    table.ForeignKey(
                        name: "fk_claim_document_checklist_item_claim_id_document_type",
                        columns: x => new { x.claim_id, x.document_type },
                        principalSchema: "documents",
                        principalTable: "checklist_item",
                        principalColumns: new[] { "claim_id", "document_type" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "document_file",
                schema: "documents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    storage_key = table.Column<string>(type: "text", nullable: false),
                    original_name = table.Column<string>(type: "text", nullable: false),
                    content_type = table.Column<string>(type: "text", nullable: false),
                    size_bytes = table.Column<long>(type: "bigint", nullable: false),
                    sha256 = table.Column<string>(type: "text", nullable: false),
                    uploaded_by = table.Column<string>(type: "text", nullable: false),
                    uploaded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_file", x => x.id);
                    table.CheckConstraint("ck_document_file_content_type", "content_type IN ('application/pdf', 'image/jpeg', 'image/png')");
                    table.CheckConstraint("ck_document_file_sha256", "sha256 ~ '^[0-9a-f]{64}$'");
                    table.CheckConstraint("ck_document_file_size", "size_bytes > 0");
                    table.CheckConstraint("ck_document_file_version", "version >= 1");
                    table.ForeignKey(
                        name: "fk_document_file_claim_document_document_id",
                        column: x => x.document_id,
                        principalSchema: "documents",
                        principalTable: "claim_document",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "document_analysis",
                schema: "documents",
                columns: table => new
                {
                    file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    detected_type = table.Column<string>(type: "text", nullable: true),
                    fields = table.Column<string>(type: "jsonb", nullable: false),
                    read_quality = table.Column<double>(type: "double precision", nullable: true),
                    flags = table.Column<List<string>>(type: "text[]", nullable: false),
                    ai_status = table.Column<string>(type: "text", nullable: false),
                    analysed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_document_analysis", x => x.file_id);
                    table.CheckConstraint("ck_document_analysis_ai_status", "ai_status IN ('Ok', 'Unavailable')");
                    table.CheckConstraint("ck_document_analysis_read_quality", "read_quality >= 0 AND read_quality <= 1");
                    table.ForeignKey(
                        name: "fk_document_analysis_files_file_id",
                        column: x => x.file_id,
                        principalSchema: "documents",
                        principalTable: "document_file",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_claim_document_claim_id_document_type",
                schema: "documents",
                table: "claim_document",
                columns: new[] { "claim_id", "document_type" });

            migrationBuilder.CreateIndex(
                name: "ix_document_file_document_id_version",
                schema: "documents",
                table: "document_file",
                columns: new[] { "document_id", "version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_document_file_storage_key",
                schema: "documents",
                table: "document_file",
                column: "storage_key",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "claim_submission",
                schema: "documents");

            migrationBuilder.DropTable(
                name: "document_analysis",
                schema: "documents");

            migrationBuilder.DropTable(
                name: "document_file",
                schema: "documents");

            migrationBuilder.DropTable(
                name: "claim_document",
                schema: "documents");

            migrationBuilder.DropTable(
                name: "checklist_item",
                schema: "documents");
        }
    }
}
