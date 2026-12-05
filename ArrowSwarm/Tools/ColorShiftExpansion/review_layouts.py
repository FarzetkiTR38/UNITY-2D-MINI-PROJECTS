"""Read the committed level formats and render a side-by-side board review."""
import argparse
import csv
import json
import os
from pathlib import Path
import re
import struct


HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
PUZZLES = ROOT / "Assets/_Project/ScriptableObjects/Puzzles"
STEPS = ((1, 0), (0, 1), (-1, 0), (0, -1))


def authored(path):
    yaml = path.read_text(encoding="utf-8-sig")

    def number(name):
        return int(re.search(rf"^  _{name}: (\d+)$", yaml, re.M)[1])

    arrow_text = yaml.split("  _arrows:\n", 1)[1].split("  _wallColors:", 1)[0]
    palette_text = yaml.split("  _wallColors:\n", 1)[1].split("  _turnBudget:", 1)[0]
    palette = [[round(255 * float(channel)) for channel in rgb]
               for rgb in re.findall(r"\{r: ([\d.eE+-]+), g: ([\d.eE+-]+), b: ([\d.eE+-]+),", palette_text)]
    arrows = []
    for arrow in arrow_text.split("  - _points:\n")[1:]:
        points = [int(v) for point in re.findall(r"\{x: (\d+), y: (\d+)\}", arrow.split("    _direction:")[0]) for v in point]
        arrows.append([int(re.search(r"_colorId: (\d+)", arrow)[1]), *points])
    return [number("width"), number("height"), number("turnBudget"), number("initialOrientation"), palette, arrows]


def packed(path):
    content = path.read_bytes()
    magic, count = struct.unpack_from("<4sH", content)
    if magic != b"ASC1" or count != 950:
        raise ValueError("Expected the 950-level Color Shift extension")
    offsets = struct.unpack_from(f"<{count + 1}I", content, 6)
    if offsets[0] != 6 + (count + 1) * 4 or offsets[-1] != len(content):
        raise ValueError("Corrupt level offsets")
    for index, (start, end) in enumerate(zip(offsets, offsets[1:]), start=51):
        cursor = start + 1 + content[start]
        width, height, count, colors = content[cursor:cursor + 4]
        cursor += 4
        palette = [list(content[cursor + i * 3:cursor + i * 3 + 3]) for i in range(colors)]
        cursor += 3 * colors
        turns, orientation = content[cursor:cursor + 2]
        cursor += 2
        arrows = []
        for _ in range(count):
            ink, length, x, y = content[cursor:cursor + 4]
            cursor += 4
            points = [ink, x, y]
            for step in range(length - 1):
                dx, dy = STEPS[(content[cursor + step // 4] >> (2 * (step % 4))) & 3]
                x, y = x + dx, y + dy
                points.extend((x, y))
            cursor += (length + 2) // 4
            arrows.append(points)
        if cursor != end:
            raise ValueError(f"Unexpected data at level {index}")
        yield [width, height, turns, orientation, palette, arrows]


def read(folder):
    boards = [authored(folder / f"ColorShift_{number}.asset") for number in range(1, 51)]
    boards.extend(packed(folder / "ColorShiftExpansion.bytes"))
    return boards


def audit(levels):
    layouts = set()
    shorts = cells = arrows = 0
    for number, (width, height, _, _, palette, paths) in enumerate(levels, start=1):
        points = [tuple(zip(p[1::2], p[2::2])) for p in paths]
        occupied = {point for line in points for point in line}
        signature = width, height, tuple(sorted(points))
        if occupied != {(x, y) for x in range(width) for y in range(height)} or sum(map(len, points)) != len(occupied):
            raise ValueError(f"Incorrect coverage on level {number}")
        if {p[0] for p in paths} != set(range(len(palette))) or signature in layouts:
            raise ValueError(f"Missing color or duplicate layout on level {number}")
        for line in points:
            if len(line) < 2 or any(abs(a[0] - b[0]) + abs(a[1] - b[1]) != 1 for a, b in zip(line, line[1:])):
                raise ValueError(f"Invalid path on level {number}")
        layouts.add(signature)
        shorts += sum(len(line) <= 4 for line in points)
        cells += len(occupied)
        arrows += len(paths)
    return {"boards": len(layouts), "arrows": arrows, "averageLength": cells / arrows, "shortShare": shorts / arrows}


def verify_game_view(folder, levels, expected_turns):
    from PIL import Image

    status = (folder / "runtime-verification.txt").read_text(encoding="utf-8-sig").strip()
    if status != "PASS: native Color Shift playthroughs and screenshots 1–1000":
        raise ValueError(f"Unity review did not complete in {folder.name}: {status}")
    fingerprints = set()
    for number, (_, _, budget, _, palette, paths) in enumerate(levels, start=1):
        stem = f"{number:04d}"
        proof = (folder / "proof" / f"{stem}.csv").read_text(encoding="utf-8-sig").strip().split(",")
        if len(proof) != 5 or not proof[0]:
            raise ValueError(f"Invalid Unity proof in {folder.name}, level {number}")
        fingerprints.add(proof[0])
        level, colors, shots, turns = map(int, proof[1:])
        if (level, colors, shots) != (number, len(palette), len(paths)) or not 0 < turns <= budget:
            raise ValueError(f"Unity proof does not match {folder.name}, level {number}")
        if expected_turns is not None and turns != expected_turns[number - 1]:
            raise ValueError(f"Unity proof has the wrong turn count at level {number}")
        for theme in ("light", "dark"):
            path = folder / "screens" / f"{stem}-{theme}.jpg"
            with Image.open(path) as image:
                if image.format != "JPEG" or image.size != (540, 960):
                    raise ValueError(f"Expected a portrait Game View JPEG at {path}")
                image.verify()
            with Image.open(path) as image:
                edge = sum(image.getpixel((2, image.height // 2)))
                if (edge > 330) != (theme == "light"):
                    raise ValueError(f"Theme mismatch at {path}")
    if len(fingerprints) != 1:
        raise ValueError(f"Mixed Unity revisions in {folder.name}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--previous", type=Path, required=True)
    parser.add_argument("--current", type=Path, default=PUZZLES)
    parser.add_argument("--output", type=Path, default=ROOT / "Captures/ColorShiftFlow")
    parser.add_argument("--unity-before", type=Path, help="Add complete Game View runs from this folder and the output folder")
    args = parser.parse_args()
    current, previous = read(args.current), read(args.previous)
    with (args.output / "catalog.csv").open(encoding="utf-8-sig", newline="") as file:
        report = list(csv.DictReader(file))
    if len(current) != 1000 or len(report) != len(current):
        raise ValueError("The review needs all 1,000 Unity-validated levels")
    turns = []
    for row, (w, h, budget, _, palette, paths) in zip(report, current):
        actual = (w, h, budget, len(palette), len(paths))
        expected = tuple(int(row[key]) for key in ("width", "height", "budget", "colors", "arrows"))
        if actual != expected:
            raise ValueError(f"Unity verification differs from the gallery on level {row['level']}")
        turns.append(int(row["required_turns"]))
    stats = {"previous": audit(previous), "current": audit(current)}
    data = {"current": current, "previous": previous, "turns": turns}
    if args.unity_before:
        verify_game_view(args.unity_before, previous, None)
        verify_game_view(args.output, current, turns)
        before = Path(os.path.relpath(args.unity_before / "screens", args.output)).as_posix()
        data["unity"] = {"before": before + "/", "after": "screens/"}
    payload = json.dumps(data, separators=(",", ":"))
    html = (HERE / "layout-review.html").read_text(encoding="utf-8").replace("__BOARD_DATA__", payload)
    pending = args.output / "index.html.tmp"
    pending.write_text(html, encoding="utf-8")
    pending.replace(args.output / "index.html")
    (args.output / "layout-metrics.json").write_text(json.dumps(stats, indent=2), encoding="utf-8")
    print(stats)


if __name__ == "__main__":
    main()
