"""T4: personnel copilot with read-only MCP tools; no approval authority (personnel-copilot)."""

from fastapi import APIRouter

from app.modules import Module

router = APIRouter()
# T4 adds this module's endpoints here.

module = Module(name="Personnel copilot", owner="T4", prefix="personnel-copilot", router=router)
