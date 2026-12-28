"""One way for every router to ask the language model, through the LiteLLM proxy.

LiteLLM speaks the OpenAI chat API for any provider, so the provider and key live in one place
(compose.yaml and .env) and no router knows which model answers. Routers never call the model
directly: they use LlmClient and treat what comes back as untrusted input.
"""

import functools
import json
import os
import re

import httpx


class LlmUnavailable(Exception):
    """The model didn't answer in time or the proxy refused. Callers fall back to no advice."""


class LlmBadOutput(Exception):
    """The model answered, but not with the JSON object we asked for."""


class LlmClient:
    def __init__(self, base_url: str, api_key: str, model: str, timeout_seconds: float = 10.0,
                 transport: httpx.AsyncBaseTransport | None = None):
        self.model = model
        self._http = httpx.AsyncClient(
            base_url=base_url,
            headers={"Authorization": f"Bearer {api_key}"},
            timeout=timeout_seconds,
            transport=transport,
        )

    async def complete_json(self, system: str, user: str) -> dict:
        """Asks the model and returns the JSON object in its answer."""
        try:
            response = await self._http.post("/v1/chat/completions", json={
                "model": self.model,
                "temperature": 0,
                "messages": [
                    {"role": "system", "content": system},
                    {"role": "user", "content": user},
                ],
            })
            response.raise_for_status()
            text = response.json()["choices"][0]["message"]["content"] or ""
        except (httpx.HTTPError, KeyError, IndexError, ValueError) as error:
            raise LlmUnavailable(str(error)) from error

        # Some models wrap JSON in prose or a code fence; take the outermost object.
        match = re.search(r"\{.*\}", text, re.DOTALL)
        try:
            value = json.loads(match.group(0)) if match else None
        except json.JSONDecodeError:
            value = None
        if not isinstance(value, dict):
            raise LlmBadOutput("The model did not return a JSON object.")
        return value


@functools.cache
def get_llm() -> LlmClient:
    """FastAPI dependency: one client for the whole app, so connections are reused.
    Settings come from the environment (see .env.example)."""
    return LlmClient(
        base_url=os.environ.get("LITELLM_BASE_URL", "http://localhost:4000"),
        api_key=os.environ.get("LITELLM_MASTER_KEY", ""),
        model=os.environ.get("AI_MODEL", "claimflow"),
    )
