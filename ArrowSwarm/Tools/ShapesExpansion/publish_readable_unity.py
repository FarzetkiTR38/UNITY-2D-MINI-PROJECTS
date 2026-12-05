"""Verify the approved Shapes catalog and publish its real Unity before/after gallery."""

from concurrent.futures import ThreadPoolExecutor
from functools import partial
from hashlib import sha256
import struct

from readable_proposal import BASELINE, GALLERY, PROJECT, WORK, read, render_review, review_row
from review_gallery import THEMES, make_previews, read_records, review_names


PACK = PROJECT / "Assets/_Project/ScriptableObjects/Puzzles/ShapesExpansion.bytes"
APPROVED = {
    "approved-candidate-subjects.json": "6843e3a13a01cdaab3fde1728196e03f2fd586e48072ce1823dea8b924a4cc0a",
    "proposal-verification.json": "5ffe5ae032f300fc0b6b007288c6f46e0d8ee50e8d56486fadf3f8618f9a2c3e",
}
AUTHORED_COUNT = 50
CATALOG_COUNT = 1000
REVISION_COUNT = 267


def package_entries(package, count):
    marker, entries = struct.unpack_from("<4sH", package)
    if marker != b"ASX1" or entries != count:
        raise ValueError("Unexpected Shapes expansion header")
    offsets = struct.unpack_from(f"<{count + 1}I", package, 6)
    if offsets[0] != 6 + len(offsets) * 4 or offsets[-1] != len(package):
        raise ValueError("Unexpected Shapes expansion extent")
    for start, end in zip(offsets, offsets[1:]):
        if start >= end:
            raise ValueError("Shapes expansion has an empty or out-of-order entry")
        yield package[start:end]


def approved_rows():
    for name, expected in APPROVED.items():
        if sha256((WORK / name).read_bytes()).hexdigest() != expected:
            raise ValueError(f"Approval hash differs for {name}")
    return (read(WORK / "approved-candidate-subjects.json")["levels"],
            read(WORK / "proposal-verification.json"))


def verify_package(package, subjects, approval):
    catalog = range(AUTHORED_COUNT + 1, CATALOG_COUNT + 1)
    if [s["level"] for s in subjects] != list(catalog) or [r["level"] for r in approval] != list(catalog):
        raise ValueError("Approval has missing or reordered Shapes slots")
    parts = list(package_entries(package, len(catalog)))
    changed = []
    for number, raw, approved in zip(catalog, parts, approval, strict=True):
        if sha256(raw).hexdigest() != approved["partSha256"]:
            raise ValueError(f"Unity package differs from approved board {number}")
        before = (BASELINE / "packed" / f"{number:04}.bin").read_bytes()
        if (before != raw) != (approved["mode"] != "keep"):
            raise ValueError(f"Incorrect change scope for Shapes {number}")
        if before != raw:
            changed.append(number)
    if len(changed) != REVISION_COUNT:
        raise ValueError(f"Expected {REVISION_COUNT} changed Shapes, found {len(changed)}")
    return parts


def require_pass(path):
    status = path.read_text(encoding="utf-8-sig").strip()
    if not status.startswith("PASS:") or "FAIL" in status or "ABORT" in status:
        raise ValueError(f"Unity did not finish cleanly in {path}: {status}")


def verified_runs(package_hash, approval):
    for name in ("editor-verification.txt", "runtime-verification.txt"):
        require_pass(GALLERY / name)
    recorded_hash = (GALLERY / "runtime-catalog-sha256.txt").read_text(encoding="utf-8-sig").strip().lower()
    records = read_records(preview=False, root=GALLERY)
    proof = records[0]["proof"].lower().split("/")
    if recorded_hash != package_hash or proof[-2:] != [package_hash, "light-dark"]:
        raise ValueError("Unity playthrough proof refers to a different Shapes package")
    current = read(GALLERY / "catalog.json")
    baseline = read(BASELINE / "catalog.json")
    if [r["level"] for r in current] != list(range(1, CATALOG_COUNT + 1)):
        raise ValueError("Unity editor catalog has missing or reordered slots")
    if current[:AUTHORED_COUNT] != baseline[:AUTHORED_COUNT]:
        raise ValueError("The first 50 authored Shapes no longer match their baseline")
    for index, (record, level) in enumerate(zip(records, current, strict=True)):
        if record.get("played_themes") != list(THEMES):
            raise ValueError(f"Unity playthrough did not finish both themes for Shapes {level['level']}")
        if (record["covered_cells"] != level["cells"] or
                record["arrows"] - record["blocked_arrows"] != level["initial_legal"] or
                record["dependency_depth"] != level["depth"]):
            raise ValueError(f"Geometry differs between editor and game on Shapes {level['level']}")
        for theme in THEMES:
            stem = f"{level['level']:04}-{theme}"
            if not (BASELINE / "screens" / f"{stem}.jpg").is_file() or not (BASELINE / "thumbs" / f"{stem}.webp").is_file():
                raise FileNotFoundError(f"Missing previous Unity capture: {stem}")
        if index < AUTHORED_COUNT:
            continue
        expected = approval[index - AUTHORED_COUNT]
        if (level["title"], level["arrows"], level["width"], level["height"], level["cells"]) != (
                expected["title"], expected["arrows"], expected["width"], expected["height"], expected["coveredCells"]):
            raise ValueError(f"Unity catalog data differs from approved Shapes {level['level']}")
    (GALLERY / "thumbs").mkdir(exist_ok=True)
    with ThreadPoolExecutor(max_workers=5) as pool:
        list(pool.map(partial(make_previews, root=GALLERY, exact_size=True), records))
    return records


def run():
    subjects, approval = approved_rows()
    package = PACK.read_bytes()
    parts = verify_package(package, subjects, approval)
    records = verified_runs(sha256(package).hexdigest(), approval)
    before = read(WORK / "baseline-subjects.json")["levels"]
    labels = review_names(WORK / "baseline-review-names.json")
    rows = []
    for entry in records[:AUTHORED_COUNT]:
        number = entry["level"]
        name = labels.get(str(number), entry["title"])
        rows.append(dict(id=number, name=name, old=name, note="İlk 50 bölümün özgün ok yerleşimi korundu.",
                         focus=False, mode="keep", arrows=entry["arrows"]))
    for original, subject, expected, part in zip(before, subjects, approval, parts, strict=True):
        row = review_row(original, subject, expected["mode"], labels, part)
        row["arrows"] = records[row["id"] - 1]["arrows"]
        rows.append(row)
    render_review(rows, GALLERY / "index.html", {"levels": len(rows), "revisions": REVISION_COUNT})
    print(f"Published {REVISION_COUNT} approved changes, {len(records) * len(THEMES)} verified wins and Unity captures.")


if __name__ == "__main__":
    run()
