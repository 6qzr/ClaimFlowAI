using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaimFlow.Api.Migrations
{
    /// <summary>
    /// The policy assistant's clause index (docs/design/t2-policy-assistant.md, #191).
    /// Written in SQL because only the AI service (Python) reads and writes these tables, and
    /// the vector type would need a pgvector package in .NET for nothing. They stay out of the
    /// EF model on purpose, so the SQLite test database never sees them.
    /// </summary>
    public partial class AddPolicyKnowledgeBase : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The pgvector/pgvector image in compose has the extension; this switches it on.
            migrationBuilder.Sql("CREATE EXTENSION IF NOT EXISTS vector;");
            migrationBuilder.Sql("""
                CREATE TABLE policy_documents (
                    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                    product_code varchar(32) NULL,
                    title varchar(200) NOT NULL,
                    version integer NOT NULL,
                    source_file varchar(200) NOT NULL UNIQUE,
                    loaded_at timestamptz NOT NULL DEFAULT now()
                );
                """);
            // product_code NULL: the general conditions, which apply to every product.
            // 256 dimensions for both the fake and the real embedding model (AI/embeddings.py).
            migrationBuilder.Sql("""
                CREATE TABLE policy_chunks (
                    id uuid PRIMARY KEY DEFAULT gen_random_uuid(),
                    document_id uuid NOT NULL REFERENCES policy_documents (id) ON DELETE CASCADE,
                    product_code varchar(32) NULL,
                    clause varchar(32) NOT NULL,
                    heading varchar(200) NOT NULL,
                    text text NOT NULL,
                    embedding vector(256) NOT NULL
                );
                CREATE INDEX ix_policy_chunks_product_code ON policy_chunks (product_code);
                CREATE INDEX ix_policy_chunks_embedding ON policy_chunks USING hnsw (embedding vector_cosine_ops);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS policy_chunks; DROP TABLE IF EXISTS policy_documents;");
        }
    }
}
