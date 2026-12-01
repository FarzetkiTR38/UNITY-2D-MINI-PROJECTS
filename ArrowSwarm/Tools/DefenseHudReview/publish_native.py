"""Verify the approved Defense rim in Unity captures before updating the gallery."""

from hashlib import sha256
import json
from pathlib import Path

import numpy as np
from PIL import Image

from render import GALLERY, HEIGHTS, WIDTH, bands, catalog_rows, frame_path, lightness, support_mask, swatch


NATIVE = GALLERY / "native"
PROTECTED = {
    "level label": (slice(92, 155), slice(110, 402)),
    "stars": (slice(75, 165), slice(424, 716)),
    "pause glyph": (slice(85, 157), slice(867, 944)),
    "tip artwork": (slice(-163, -91), slice(175, 248)),
    "freeze artwork": (slice(-163, -91), slice(834, 905)),
}


def load(path, height):
    with Image.open(path) as image:
        if image.format != "PNG" or image.size != (WIDTH, height):
            raise ValueError(f"Unexpected native PNG dimensions in {path}")
        return np.asarray(image.convert("RGB"))


def require_pass(folder):
    evidence = (NATIVE / str(folder) / "verification.txt").read_text(encoding="utf-8-sig")
    if evidence.splitlines()[0] != "PASS: Defense themes":
        raise ValueError(f"Unity review did not finish cleanly in {folder}")
    return evidence


def publish():
    entries = json.loads((GALLERY / "themes.json").read_text(encoding="utf-8"))
    rows = list(catalog_rows())
    if len(rows) != 31 or len(entries) != 31 or sum(row["softening"] > 0 for row in rows) != 11:
        raise ValueError("Expected 31 themes with the 11 approved adjustments")
    require_pass("rotation")
    if "invokes the production pause control" not in require_pass("pause"):
        raise ValueError("The themed pause control was not exercised")

    audit = {}
    for height in HEIGHTS:
        evidence = require_pass(height)
        old = [bands(load(frame_path(row, height), height)) for row in rows]
        support = support_mask(rows, old)[0]
        for row, proposal, before in zip(rows, entries, old, strict=True):
            key = row["id"]
            if (key != proposal["id"] or row["level"] != proposal["level"] or
                    not np.isclose(row["softening"] * 100, proposal["strength"])):
                raise ValueError(f"Catalog value differs from the proposal: {key}")
            if f"Level {row['level']} / {key} applies the theme rim" not in evidence:
                raise ValueError(f"Native HUD material was not checked: {key}")
            original = frame_path(row, height)
            if sha256(original.read_bytes()).hexdigest() != proposal["versions"][str(height)]["baselineSha256"]:
                raise ValueError(f"Approval baseline changed: {key}")
            current = NATIVE / str(height) / original.name
            after = bands(load(current, height))
            for name, region in PROTECTED.items():
                if name == "level label":
                    # TMP can round a handful of edge pixels differently between sessions.
                    difference = np.abs(before[region].astype(np.int16) - after[region]).max(axis=2)
                    if difference.max() <= 3 and np.count_nonzero(difference) <= 16:
                        continue
                if not np.array_equal(before[region], after[region]):
                    raise ValueError(f"Protected {name} changed in {key} at {height}")
            start, result = [float(np.percentile(lightness(pixels[support]), 65)) for pixels in (before, after)]
            if row["softening"] > 0:
                if abs(result - proposal["after"]) > 1 or start - result < 1.5:
                    raise ValueError(f"Native rim differs from the approved appearance: {key} at {height}")
            elif abs(start - result) > .1:
                raise ValueError(f"Original rim brightness changed: {key} at {height}")
            item = audit.setdefault(key, {"strength": proposal["strength"], "versions": {}, "afterByHeight": {}})
            item["versions"][height] = current.relative_to(GALLERY).as_posix()
            item["afterByHeight"][height] = round(result, 2)
            item.setdefault("swatches", [swatch(before[support]), swatch(after[support])])
    for item in audit.values():
        item["after"] = round(sum(item["afterByHeight"].values()) / len(HEIGHTS), 1)
    temporary = GALLERY / "native-audit.tmp"
    temporary.write_text(json.dumps(audit, ensure_ascii=False, indent=2), encoding="utf-8")
    temporary.replace(GALLERY / "native-audit.json")
    draft = GALLERY / "index.tmp"
    draft.write_bytes(Path(__file__).with_name("index.html").read_bytes())
    draft.replace(GALLERY / "index.html")
    print("Verified 62 native captures against the approved catalog and published the original gallery.")


if __name__ == "__main__":
    publish()
