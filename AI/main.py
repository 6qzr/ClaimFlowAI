from fastapi import FastAPI

# Each trainee adds an APIRouter in routers/ and includes it here.
app = FastAPI(title="ClaimFlow AI")


@app.get("/health")
def health():
    return {"status": "ok"}
