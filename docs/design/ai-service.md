# The AI service and LiteLLM

Every AI feature in ClaimFlow goes through the same path. Copy it for your module.

```
Angular → .NET API → AI service (FastAPI) → LiteLLM proxy → the model
```

| Part | Job |
|---|---|
| .NET API | Decides whether to ask, applies thresholds from T5's settings, saves what the AI said, and carries on without advice when the AI fails. |
| AI service | Builds the prompt and checks the answer. One router per feature in `AI/routers/`. |
| LiteLLM | One OpenAI-style endpoint for any provider. The provider and key live in `.env` only. |

## The rules

1. **AI advises, people decide.** An AI answer never changes a claim on its own.
2. **The model's answer is untrusted input.** Keep only values you offered (for example the
   category codes you sent). Anything else is dropped, so a prompt injection can't add an action.
3. **Customer text is data.** Put it between tags (`<customer_text>`) and say in the system
   prompt that it is never an instruction.
4. **Fail safely.** The AI service answers `503` when the model is unavailable and `502` when its
   answer is unusable. The caller treats both as "no advice" and the customer carries on.
5. **No keys in the repo.** Keys go in `.env`. The AI service only knows the model alias
   (`claimflow`), never the provider.

## Adding a feature

1. Add `AI/routers/<feature>.py` with an `APIRouter`, and include it in `AI/main.py`.
2. Take `llm: LlmClient = Depends(get_llm)` and call `await llm.complete_json(system, user)`.
3. Check the answer against what you allowed before returning it (see `allowed()` in
   `routers/components.py`).
4. Test with a fake: override `get_llm` with an object that has `complete_json` (see
   `AI/tests/test_components.py`). CI never calls a real model.

## Running it

- `docker compose up -d` starts LiteLLM on port 4000 next to PostgreSQL.
- `cd AI; uv run --env-file ../.env uvicorn main:app --reload` starts the AI service on port 8000.
- `cd AI; uv run pytest` runs the tests.
- `cd AI; uv run --env-file ../.env python -m ingest` loads the policy documents into the clause
  index (after `dotnet ef database update`; safe to repeat).
- Without a key: set `AI_MODEL=claimflow-fake` and `EMBEDDING_MODEL=fake` in `.env`. Suggestions
  are empty, and the policy assistant answers with the best-matching clause.

## Endpoints

### `POST /suggest-components` (T2, BR-INC-08)

Which of the offered categories fit the customer's description, with a confidence from 0 to 1.
The .NET API drops suggestions below `classification.min_confidence` (0.6).

Request:

```json
{
  "description": "Someone reversed into me and cracked the windscreen",
  "categories": [
    { "code": "windscreen", "name": "Windscreen" },
    { "code": "own_vehicle_damage", "name": "Own vehicle damage" },
    { "code": "other_uncertain", "name": "Other / uncertain" }
  ]
}
```

Response `200`:

```json
{
  "suggestions": [
    { "code": "windscreen", "confidence": 0.92 },
    { "code": "own_vehicle_damage", "confidence": 0.71 }
  ],
  "model": "claimflow"
}
```

Errors: `422` invalid request (empty description, no categories), `502` unusable model answer,
`503` model unavailable.

### `POST /policy-assistant/answer` (T2, #191)

Answers a question about one product's policy from the clause index, with citations. Called only
by the .NET API, which decides whose policy it is. Full contract:
[t2-policy-assistant.md](t2-policy-assistant.md).

