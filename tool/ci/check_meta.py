"""Finds assets without their .meta file and the other way round.

Unity makes up a new id for an asset without one, which breaks references.
"""
import sys
from pathlib import Path

problems = []
for path in Path("Assets").rglob("*"):
    # Unity ignores hidden items.
    if any(part.startswith(".") for part in path.parts):
        continue
    if path.suffix == ".meta":
        if not path.with_suffix("").exists():
            problems.append(f"{path} belongs to nothing")
    elif not Path(f"{path}.meta").exists():
        problems.append(f"{path} has no .meta file")
if problems:
    sys.exit("\n".join(problems))
print("Every asset has its .meta file.")
