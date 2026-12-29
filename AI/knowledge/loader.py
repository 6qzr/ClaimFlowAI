"""Reads the synthetic policy documents in knowledge/policies: one chunk per clause.

A document starts with front matter (product, title, version); each clause is a "## <ID> <title>"
heading followed by its text.
"""

import pathlib
import re
from dataclasses import dataclass, field

POLICIES = pathlib.Path(__file__).parent / "policies"
CLAUSE = re.compile(r"^## (\S+) (.+)$", re.MULTILINE)
# "(BR-COV-02)" or "(BR-POL-03, BR-POL-05)": kept in the files for traceability, not shown to customers.
RULES = re.compile(r"\s*\((BR-[A-Z]+-\d+(?:, BR-[A-Z]+-\d+)*)\)")


@dataclass
class Clause:
    clause: str
    heading: str
    text: str
    rules: list[str] = field(default_factory=list)  # the assumed rules this clause restates


@dataclass
class Document:
    product: str | None  # None: the general conditions, which apply to every product
    title: str
    version: int
    source_file: str
    clauses: list[Clause] = field(default_factory=list)


def load(path: pathlib.Path) -> Document:
    text = path.read_text(encoding="utf-8")
    meta_block, body = text.split("---", 2)[1:]
    meta = dict(line.split(":", 1) for line in meta_block.strip().splitlines())
    meta = {k.strip(): v.strip() for k, v in meta.items()}
    product = None if meta["product"] == "general" else meta["product"]
    document = Document(product, meta["title"], int(meta["version"]), path.name)
    headings = list(CLAUSE.finditer(body))
    for i, match in enumerate(headings):
        end = headings[i + 1].start() if i + 1 < len(headings) else len(body)
        raw = body[match.end():end].strip()
        rules = [rule for group in RULES.findall(raw) for rule in group.split(", ")]
        text = re.sub(r"\s+([.;])", r"\1", RULES.sub("", raw)).strip()
        document.clauses.append(Clause(match.group(1), match.group(2).strip(), text, rules))
    return document


def load_all(folder: pathlib.Path = POLICIES) -> list[Document]:
    return [load(path) for path in sorted(folder.glob("*.md"))]


def products(folder: pathlib.Path = POLICIES) -> set[str]:
    return {d.product for d in load_all(folder) if d.product}
