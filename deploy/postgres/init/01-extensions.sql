-- Runs once, when the database volume is first created.
-- pgvector stores the AI service's embeddings (Python owns those tables through Alembic).
CREATE EXTENSION IF NOT EXISTS vector;
