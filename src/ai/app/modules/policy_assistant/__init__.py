"""T1: policy RAG. Ingestion, version-filtered pgvector search, cited answers (policy-assistant)."""

from fastapi import APIRouter

from app.modules import Module

router = APIRouter()
# T1 adds this module's endpoints here.

module = Module(name="Policy assistant", owner="T1", prefix="policy-assistant", router=router)
