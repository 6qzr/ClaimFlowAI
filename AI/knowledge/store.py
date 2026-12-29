"""The clause index in PostgreSQL (pgvector). The tables come from the .NET migration
AddPolicyKnowledgeBase; this module only reads and writes rows, with parameterised SQL.
"""

import functools
import os
from dataclasses import dataclass
from typing import Protocol

import psycopg

from knowledge.loader import Document


@dataclass
class Found:
    chunk_id: str
    clause: str
    title: str
    text: str
    distance: float  # cosine distance: 0 is identical, 2 is opposite


class ClauseStore(Protocol):
    async def search(self, product: str, embedding: list[float], limit: int) -> list[Found]: ...


def vector(values: list[float]) -> str:
    """pgvector's text form, so no extra driver package is needed."""
    return "[" + ",".join(f"{v:.6f}" for v in values) + "]"


class PostgresClauseStore:
    def __init__(self, url: str):
        self.url = url

    async def search(self, product: str, embedding: list[float], limit: int) -> list[Found]:
        # Filter by product BEFORE ranking: another product's clauses can never be returned.
        async with await psycopg.AsyncConnection.connect(self.url) as db:
            rows = await (await db.execute(
                """
                SELECT c.id::text, c.clause, d.title || ': ' || c.heading, c.text, c.embedding <=> %s::vector
                FROM policy_chunks c JOIN policy_documents d ON d.id = c.document_id
                WHERE c.product_code = %s OR c.product_code IS NULL
                ORDER BY c.embedding <=> %s::vector
                LIMIT %s
                """,
                (vector(embedding), product, vector(embedding), limit),
            )).fetchall()
        return [Found(*row) for row in rows]

    async def replace(self, document: Document, embeddings: list[list[float]]) -> None:
        """Loads one document, replacing its earlier chunks: running ingest twice is safe."""
        async with await psycopg.AsyncConnection.connect(self.url) as db, db.transaction():
            await db.execute("DELETE FROM policy_documents WHERE source_file = %s", (document.source_file,))
            row = await (await db.execute(
                "INSERT INTO policy_documents (product_code, title, version, source_file) VALUES (%s, %s, %s, %s) RETURNING id",
                (document.product, document.title, document.version, document.source_file),
            )).fetchone()
            assert row is not None
            for clause, embedding in zip(document.clauses, embeddings, strict=True):
                await db.execute(
                    "INSERT INTO policy_chunks (document_id, product_code, clause, heading, text, embedding)"
                    " VALUES (%s, %s, %s, %s, %s, %s::vector)",
                    (row[0], document.product, clause.clause, clause.heading, clause.text, vector(embedding)),
                )


@functools.cache
def get_store() -> ClauseStore:
    return PostgresClauseStore(os.environ.get("DATABASE_URL", "postgresql://claimflow:claimflow@localhost:5432/claimflow"))
