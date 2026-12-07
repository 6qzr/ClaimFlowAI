"""T3: document analysis. Type, field extraction, readability and consistency checks
(document-intelligence)."""

from fastapi import APIRouter

from app.modules import Module

router = APIRouter()
# T3 adds this module's endpoints here.

module = Module(
    name="Document intelligence", owner="T3", prefix="document-intelligence", router=router
)
