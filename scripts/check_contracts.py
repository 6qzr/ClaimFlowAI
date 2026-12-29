"""Fails when an API endpoint exists in code but no contract in docs/design mentions it.

Run from the repository root: python scripts/check_contracts.py
After the Day 20 freeze, a new endpoint needs its contract in the same pull request.
"""

import pathlib
import re
import sys

CONTROLLERS = pathlib.Path("Backend/ClaimFlow.Api/Controllers")
DOCS = pathlib.Path("docs/design")

# Endpoints that existed before the freeze without a contract. Each owner removes their
# lines when the contract is written; nothing new may be added here (see docs/design/contracts.md).
KNOWN_GAPS = {
    "GET /api/documents/claims/{}/checklist",          # T3
    "POST /api/documents/claims/{}/documents",         # T3
    "POST /api/documents/{}/files",                    # T3
    "POST /api/personnel/login",                       # T4
    "GET /api/personnel/claims/{}",                    # T4
    "POST /api/personnel/claims/{}/transitions",       # T4
    "GET /api/personnel/department/claims/{}",         # T4
    "GET /api/admin/users",                            # T5
    "POST /api/admin/users",                           # T5
    "PUT /api/admin/users/{}",                         # T5
    "GET /api/admin/departments",                      # T5
    "POST /api/admin/departments",                     # T5
    "PUT /api/admin/departments/{}",                   # T5
}

ROUTE = re.compile(r'\[Route\("([^"]+)"\)\]')
ACTION = re.compile(r'\[Http(Get|Post|Put|Patch|Delete)(?:\("([^"]*)"\))?\]')


def endpoints():
    """Every (verb, path) from the controllers, with {parameters} written as {}."""
    for file in sorted(CONTROLLERS.glob("*.cs")):
        text = file.read_text(encoding="utf-8")
        route = ROUTE.search(text)
        base = route.group(1) if route else ""
        base = base.replace("[controller]", file.stem.removesuffix("Controller").lower())
        for verb, template in ACTION.findall(text):
            # A template starting with / replaces the controller route.
            path = template if template.startswith("/") else f"/{base}/{template}".rstrip("/")
            yield verb.upper(), re.sub(r"\{[^}]*\}", "{}", re.sub(r"/+", "/", path))


def documented(verb, path, docs):
    """True if a doc names the verb and the path, with or without its /api/<area> prefix.

    Docs write it as `PUT /drafts/{id}/vehicle`, in a table (| PUT | /drafts/{id}/vehicle |),
    as a list (GET, POST /api/admin/categories) or with an example value for a parameter.
    """
    parts = path.strip("/").split("/")
    for start in range(0, min(3, len(parts) - 1)):
        tail = "/" + "/".join(parts[start:])
        route = re.escape(tail).replace(r"\{\}", r"(\{[^}]*\}|[\w-]+)")
        if re.search(rf"\b{verb}[\s|`,A-Z]{{1,14}}{route}(?![\w/{{])", docs):
            return True
    return False


def main():
    # contracts.md is the register: it names the gaps, so it doesn't count as their contract.
    docs = "\n".join(p.read_text(encoding="utf-8") for p in DOCS.glob("*.md") if p.name != "contracts.md")
    missing, fixed = [], []
    for verb, path in endpoints():
        key = f"{verb} {path}"
        if documented(verb, path, docs):
            if key in KNOWN_GAPS:
                fixed.append(key)
        elif key not in KNOWN_GAPS:
            missing.append(key)
    for key in fixed:
        print(f"Documented now, remove from KNOWN_GAPS: {key}")
    for key in missing:
        print(f"No contract in docs/design for: {key}")
    if missing:
        print("\nAdd the endpoint to its team's contract doc (see docs/design/contracts.md).")
        return 1
    print("Every endpoint has a contract.")
    return 0


if __name__ == "__main__":
    sys.exit(main())
