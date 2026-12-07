"""The module contract: one package per work package, each mounted at /api/{prefix}.

Mirrors IModule in the .NET API. Owners add routes to their own module's router only.
"""

from dataclasses import dataclass

from fastapi import APIRouter, FastAPI


@dataclass(frozen=True)
class Module:
    name: str
    owner: str  # T1-T5
    prefix: str
    router: APIRouter


def all_modules() -> list[Module]:
    # Imported here so each package stays independent of the others.
    from app.modules import (
        document_intelligence,
        incident_ai,
        ops_reporting,
        personnel_copilot,
        policy_assistant,
    )

    return [
        policy_assistant.module,
        incident_ai.module,
        document_intelligence.module,
        personnel_copilot.module,
        ops_reporting.module,
    ]


def mount_modules(app: FastAPI, modules: list[Module]) -> None:
    for module in modules:
        app.include_router(module.router, prefix=f"/api/{module.prefix}", tags=[module.name])
