# ClaimFlow AI

An AI-enabled motor insurance claims platform for **Aman Insurance**, a fictitious insurer. Built as a
six-week, five-engineer training project (Codeline Final Integrated Engineering Assignment).

> **Training prototype.** All customers, vehicles, policies, documents and government services are
> synthetic or simulated. Never commit real personal data or secrets: this repository is public.

## What it does

Customers verify their identity, view their policies, describe an incident in English or Arabic,
confirm AI-proposed claim components, upload supporting documents and submit a claim. Insurance
personnel review, route and process the claim, and customers track its status.

## How we work: Spec-Driven Development with OpenSpec

Behavior is agreed in [`openspec/`](openspec/) **before** code is written:

1. Propose a change in `openspec/changes/<change-id>/` (proposal, design, tasks, spec deltas).
2. Validate it: `openspec validate <change-id> --strict`.
3. Review and approve it, then implement its `tasks.md`.
4. Archive it into `openspec/specs/`, the living source of truth.

## Team

| Trainee | Module |
|---|---|
| T1 | Identity, vehicle and policy retrieval; RAG policy assistant |
| T2 | Incident conversation, claim classification and draft |
| T3 | Document intelligence, completeness and claim receipt |
| T4 | Personnel tracker, approvals, departmental workflow and MCP copilot |
| T5 | Administration, configuration, n8n, reporting and notifications |

## Stack

Angular · ASP.NET Core (.NET 10) + EF Core · Python 3.12 + FastAPI + Pydantic + SQLAlchemy/Alembic ·
LangChain/LangGraph · PostgreSQL 16 + pgvector · LiteLLM (OpenAI) · n8n · Docker Compose · GitHub Actions.

## Getting started

Setup and run instructions are added as the platform foundation is built (Sprint 1).
