# T2 Policy Assistant Contract: Questions About Your Own Policy

Owner: T2 (was T1's; kept at full scope)
Issue: #191
Consumers: the customer chat (T2), the customer status screen (T4, #198), the staff copilot (T4, #199)

The customer asks a question in the chat ("Does my policy cover a cracked windscreen?") and gets
an answer taken only from their own policy, with the clauses it came from. The assistant explains
what the policy says. It never says whether a claim will be approved or paid: only a person decides.

## 1. How a question flows

```
Angular → .NET API (who is asking, which policy) → AI service (search + answer) → LiteLLM
                                                        ↓
                                        PostgreSQL: policy clauses (pgvector)
```

| Step | Who | What |
|---|---|---|
| 1 | Web app | Sends the question and, when the customer has several policies, which one. |
| 2 | .NET API | Reads the session (BR-ID-01, BR-ID-02), checks the policy is the customer's, and reads the version in force today: product, dates, insured value, number of named drivers. |
| 3 | .NET API | Sends the question with those facts to the AI service. The browser never calls the AI service, and the AI service never sees a customer ID, name, mobile or licence. |
| 4 | AI service | Searches only the clauses for that product and the general conditions, and answers from what it finds. |
| 5 | AI service | Keeps only citations to clauses it actually retrieved; the quoted text comes from the database, not from the model. |
| 6 | .NET API | Saves the question and answer, and returns them to the chat. |

## 2. Rules

| Rule | What happens |
|---|---|
| Own policy only | The policy comes from the session. After Option B it is the one policy; after Option A the customer picks one if they have several. Someone else's policy is `404`, as if it didn't exist. |
| Answers come from the clauses | Every statement in an answer has a citation. If no clause is close enough to the question, the status is `unknown` and the customer is pointed to a person. Nothing is invented. |
| No decisions | Questions about a specific claim's outcome or payment ("Will you pay for my bumper?") get status `out_of_scope` and a fixed sentence explaining that a person reviews every claim. |
| The policy facts beat the documents | The product, dates and insured value come from the .NET API (the policy record). The documents only explain what that product includes. |
| Lapsed or ended policy | The answer says the policy isn't in force today and still explains its terms, as BR-POL-03 and BR-POL-05 allow a person to review. |
| Language | The question can be English, Arabic or mixed. The answer is in the question's language, and the quoted clauses stay in English (the documents are in English). |
| AI down or slow (over 15 seconds) | Status `unavailable` with a fixed sentence. The chat carries on. |
| Limits | A question is 1 to 500 characters. A session can ask 10 questions a minute; more is `429`. |

## 3. The .NET endpoint (customer)

`POST /api/assistant/policy-questions`

Request:

```json
{ "question": "Does my policy cover a cracked windscreen?", "policyId": "40000000-0000-0000-0000-000000000001" }
```

`policyId` is optional when the session can see only one policy.

Response `200`:

```json
{
  "status": "answered",
  "answer": "Yes. Your Comprehensive policy covers windscreen damage up to OMR 150, with an excess of OMR 10.",
  "citations": [
    { "clause": "COMP-3.3", "title": "Comprehensive policy wording: Windscreen", "quote": "Windscreen and window glass damage is covered up to OMR 150 per claim. An excess of OMR 10 applies." }
  ],
  "policyNumber": "AMN-POL-0001",
  "productCode": "comprehensive"
}
```

| `status` | When | `answer` | `citations` |
|---|---|---|---|
| `answered` | Clauses support the answer | The answer | At least one |
| `unknown` | No clause is close enough | "I can't find that in your policy. A member of our team can help when you send your claim." | Empty |
| `out_of_scope` | Asks for a claim decision or payment | "I can explain what your policy says, but a person reviews every claim and decides." | Empty |
| `unavailable` | AI down, slow or unusable answer | "I can't answer policy questions right now. You can still report your incident." | Empty |

Errors: `400` empty or too long question, or several policies and no `policyId`; `401` no session;
`404` policy not the customer's; `429` too many questions.

## 4. The AI service endpoint (internal)

`POST /policy-assistant/answer` on the AI service (see [ai-service.md](ai-service.md)). Only the
.NET API calls it; the AI service has no public port in `compose.release.yaml`.

Request:

```json
{
  "question": "Does my policy cover a cracked windscreen?",
  "policy": { "productCode": "comprehensive", "inForceToday": true, "startDate": "2026-10-01", "endDate": "2027-09-30", "insuredValue": 9500.000 }
}
```

Response `200`: `{ "status", "answer", "citations": [{ "chunkId", "clause", "title", "quote" }], "model" }`.
`503` when the model is unavailable, `502` for an unusable answer; the .NET API turns both into
status `unavailable`.

The staff copilot (#199) uses this same AI endpoint through its own .NET endpoint, scoped to the
claim's policy. T4 adds that endpoint to its contract.

## 5. The knowledge base

| Table | Columns | Notes |
|---|---|---|
| `policy_documents` | id, product_code (null = general conditions), title, version, source_file, loaded_at | One row per document |
| `policy_chunks` | id, document_id FK, clause, text, embedding `vector`, product_code | One row per clause; HNSW index on `embedding` |

- The tables are created by an EF Core migration (one migration history for the whole database);
  the AI service reads and writes them with plain SQL.
- The documents are synthetic Markdown files in `AI/knowledge/policies/`, one per product plus the
  general conditions. **They state only the approved assumed rules** (BR-COV-01 to BR-COV-06,
  BR-POL-01 to BR-POL-05). Any clause beyond those goes to the product owner first.
- `uv run python -m ingest` loads them: one chunk per clause, embedded through LiteLLM (alias
  `claimflow-embed`). Running it again replaces a document's chunks, so it is safe to repeat.
- Search filters by `product_code` (the policy's product, or general) before ranking by
  similarity, so another product's clauses can never be cited.

## 6. What is saved

`policy_questions`: id, session subject (`customer:{id}` or `policy:{id}`), policy_id, question,
status, answer, cited chunk IDs, model, asked_at. The customer never sees another subject's
questions; staff see them only through the claim, later.

## 7. Open questions

1. (PO) Is policy wording written only from BR-COV and BR-POL enough for the demo, or should it include a claims procedure and contact clauses?
2. (PO) Should a policy-only session (Option B, for example a company car's driver) be able to ask about the insured value?
3. (T4) Does the status screen (#198) need the question history, or only a link to ask?
