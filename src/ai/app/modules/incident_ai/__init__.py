"""T2: incident graph. Extraction, follow-up questions, classification (incident-extraction,
claim-classification)."""

from fastapi import APIRouter

from app.modules import Module

router = APIRouter()
# T2 adds this module's endpoints here.

module = Module(name="Incident AI", owner="T2", prefix="incident-ai", router=router)
