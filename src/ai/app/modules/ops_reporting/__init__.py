"""T5: operations summaries. Daily digest and narrative over metrics the API computed
(management-reporting)."""

from fastapi import APIRouter

from app.modules import Module

router = APIRouter()
# T5 adds this module's endpoints here.

module = Module(name="Ops reporting", owner="T5", prefix="ops-reporting", router=router)
