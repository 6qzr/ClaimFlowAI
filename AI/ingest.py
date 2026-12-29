"""Loads the policy documents into the clause index: uv run python -m ingest

Run it after `dotnet ef database update` and whenever a document in knowledge/policies changes.
Each run replaces a document's clauses, so it is safe to repeat.
"""

import asyncio

from embeddings import get_embedder
from knowledge.loader import load_all
from knowledge.store import PostgresClauseStore, get_store


async def main() -> None:
    store = get_store()
    assert isinstance(store, PostgresClauseStore)
    embedder = get_embedder()
    for document in load_all():
        texts = [f"{c.heading}. {c.text}" for c in document.clauses]
        await store.replace(document, await embedder.embed(texts))
        print(f"{document.source_file}: {len(document.clauses)} clauses")


if __name__ == "__main__":
    asyncio.run(main())
