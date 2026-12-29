"""Turns text into vectors for the policy search, through LiteLLM or a local fake.

Both give 256 numbers, the size of the policy_chunks.embedding column. With EMBEDDING_MODEL=fake
no key is needed: words are hashed into the vector, so a question finds clauses that share its
words. Good enough for a demo and for tests; a real embedding model also finds synonyms.
"""

import functools
import hashlib
import math
import os
import re
from typing import Protocol

import httpx

DIMENSIONS = 256
STOP_WORDS = {"a", "about", "an", "and", "any", "are", "be", "by", "can", "car", "cover", "covered", "do",
              "does", "for", "get", "have", "how", "i", "if", "in", "is", "it", "me", "my", "of", "on",
              "or", "policy", "the", "this", "to", "under", "what", "when", "will", "with", "you", "your"}
# A few everyday words mapped to the words the clauses use. Only the fake needs this; a real
# embedding model already knows that "stolen" is about theft.
SYNONYMS = {"stolen": "theft", "steal": "theft", "stole": "theft", "crack": "windscreen", "cracked": "windscreen",
            "glass": "windscreen", "windshield": "windscreen", "accident": "incident", "crash": "incident",
            "breakdown": "roadside", "tow": "towing", "brother": "driver", "wife": "driver", "son": "driver",
            "friend": "driver", "someone": "driver", "flooded": "flood", "burn": "fire", "burned": "fire"}


def stem(word: str) -> str:
    """Rough suffix stripping, enough that drive, driver and driving meet."""
    for suffix in ("ing", "er", "ed", "s"):
        if len(word) > len(suffix) + 3 and word.endswith(suffix):
            return word[: -len(suffix)]
    return word


class Embedder(Protocol):
    async def embed(self, texts: list[str]) -> list[list[float]]: ...


class FakeEmbedder:
    async def embed(self, texts: list[str]) -> list[list[float]]:
        return [self._one(text) for text in texts]

    @staticmethod
    def _one(text: str) -> list[float]:
        vector = [0.0] * DIMENSIONS
        for word in re.findall(r"[a-z\u0600-\u06ff]+", text.lower()):
            word = SYNONYMS.get(word, word)
            if word in STOP_WORDS:
                continue
            word = stem(word)
            vector[int(hashlib.md5(word.encode()).hexdigest(), 16) % DIMENSIONS] += 1.0
        norm = math.sqrt(sum(v * v for v in vector)) or 1.0
        return [v / norm for v in vector]


class LiteLlmEmbedder:
    def __init__(self, base_url: str, api_key: str, model: str):
        self.model = model
        self._http = httpx.AsyncClient(base_url=base_url, headers={"Authorization": f"Bearer {api_key}"}, timeout=10.0)

    async def embed(self, texts: list[str]) -> list[list[float]]:
        response = await self._http.post("/v1/embeddings", json={"model": self.model, "input": texts, "dimensions": DIMENSIONS})
        response.raise_for_status()
        return [item["embedding"] for item in sorted(response.json()["data"], key=lambda d: d["index"])]


@functools.cache
def get_embedder() -> Embedder:
    model = os.environ.get("EMBEDDING_MODEL", "claimflow-embed")
    if model == "fake":
        return FakeEmbedder()
    return LiteLlmEmbedder(os.environ.get("LITELLM_BASE_URL", "http://localhost:4000"),
                           os.environ.get("LITELLM_MASTER_KEY", ""), model)
