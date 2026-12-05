"""Publish the native Unity arrow touch captures in ReviewHub."""

import csv
import json
import shutil
from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parents[2]
REVIEW = ROOT / "Captures/ArrowTouchReview"
CASE_IDS = [f"{mode}-{action}" for mode in ("defense", "shapes", "color-shift") for action in ("gap", "shaft")]
CROP_SIZE = 230


def review_frames(height):
    folder = REVIEW / "native" / str(height)
    results = (folder / "results.txt").read_text(encoding="utf-8-sig").splitlines()
    if results[0] != "PASS":
        raise ValueError(f"Unity reported a failure at 1080×{height}: {results}")
    with (folder / "presses.csv").open(encoding="utf-8-sig", newline="") as file:
        presses = {press["case"]: press for press in csv.DictReader(file)}
    if set(presses) != set(CASE_IDS):
        raise ValueError(f"Missing or unexpected screenshots for 1080×{height}: {list(presses)}")

    cases = {}
    for case_id, press in presses.items():
        x, y = float(press["x"]) * 1080, float(press["y"]) * height
        left = max(0, min(round(x - CROP_SIZE / 2), 1080 - CROP_SIZE))
        top = max(0, min(round(y - CROP_SIZE / 2), height - CROP_SIZE))
        cases[case_id] = {"level": int(press["level"]), "x": (x - left) / CROP_SIZE, "y": (y - top) / CROP_SIZE}
        for stage in ("before", "after"):
            with Image.open(folder / f"{case_id}-{stage}.png") as frame:
                if frame.size != (1080, height):
                    raise ValueError(f"{case_id} {stage}: expected 1080×{height}, got {frame.size}")
                frame.crop((left, top, left + CROP_SIZE, top + CROP_SIZE)).save(
                    folder / f"{case_id}-{stage}-crop.webp", lossless=True
                )
    return {"cases": cases, "results": results[1:]}


def main():
    data = {height: review_frames(height) for height in (1920, 2400)}
    shutil.copyfile(Path(__file__).with_name("index.html"), REVIEW / "index.html")
    (REVIEW / "data.json").write_text(json.dumps(data, ensure_ascii=False, indent=2), encoding="utf-8")


if __name__ == "__main__":
    main()
