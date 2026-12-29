from fastapi import FastAPI, Request
from fastapi.responses import JSONResponse

from llm import LlmBadOutput, LlmUnavailable
from routers import components, policy_assistant

# Each trainee adds an APIRouter in routers/ and includes it here.
app = FastAPI(title="ClaimFlow AI")
app.include_router(components.router)
app.include_router(policy_assistant.router)


@app.get("/health")
def health():
    return {"status": "ok"}


# The callers (the .NET API) treat both as "no advice" and carry on without AI.
@app.exception_handler(LlmUnavailable)
async def unavailable(_: Request, error: LlmUnavailable):
    return JSONResponse(status_code=503, content={"detail": "The AI model is unavailable."})


@app.exception_handler(LlmBadOutput)
async def bad_output(_: Request, error: LlmBadOutput):
    return JSONResponse(status_code=502, content={"detail": "The AI model gave an unusable answer."})
