"""Independently certify decoded paths against their authored subject before publishing ASX1."""
import argparse
import csv
import json
import hashlib
import statistics
import struct
from pathlib import Path


ROOT = Path(__file__).resolve().parents[2]
STEPS = ((1, 0), (0, 1), (-1, 0), (0, -1))


def inside(x, y, width, height):
    return 0 <= x < width and 0 <= y < height


def inspect(data, subject):
    cursor = 0

    def read(size):
        nonlocal cursor
        chunk = data[cursor:cursor + size]
        if len(chunk) != size:
            raise ValueError("Truncated record")
        cursor += size
        return chunk

    title = read(read(1)[0]).decode("utf-8")
    width, height, count = read(3)
    assert title == subject["title"] and (width, height) == (subject["width"], subject["height"])
    assert 30 <= count <= 40
    source = {(x, height - 1 - y): subject["palette"][int(c)].upper()
              for y, row in enumerate(subject["rows"]) for x, c in enumerate(row) if c != "."}
    owners, heads, paths, inks = {}, [], [], []
    correct = 0
    for index in range(count):
        color = "#" + read(3).hex().upper()
        size, x, y = read(3)
        assert size >= 2 and color in subject["palette"]
        encoded = read((size + 2) // 4)
        points = [(x, y)]
        for p in range(size - 1):
            dx, dy = STEPS[(encoded[p // 4] >> (2 * (p % 4))) & 3]
            x += dx
            y += dy
            points.append((x, y))
        hx, hy = points[0]
        nx, ny = points[1]
        heads.append((hx, hy, hx - nx, hy - ny))
        for cell in points:
            assert cell in source and cell not in owners
            owners[cell] = index
            correct += source[cell] == color
        paths.append(points)
        inks.append(color)
    assert cursor == len(data) and source.keys() == owners.keys()
    assert len({(dx, dy) for x, y, dx, dy in heads}) == 4

    # Raycast against the live set from scratch at each layer, including the arrow's own shaft.
    alive = set(range(count))
    widths = []
    witness = []
    while alive:
        ready = []
        for arrow in sorted(alive):
            x, y, dx, dy = heads[arrow]
            x, y = x + dx, y + dy
            while inside(x, y, width, height):
                if owners.get((x, y)) in alive:
                    break
                x, y = x + dx, y + dy
            else:
                ready.append(arrow)
        if not ready:
            raise ValueError(f"Blocked cycle at {title}")
        widths.append(len(ready))
        witness.extend(ready)
        alive.difference_update(ready)
    assert len(widths) >= 3 and widths[0] / count <= .58 and len(witness) == count
    layout = hashlib.sha256(repr(sorted(paths)).encode()).hexdigest()
    return dict(level=subject["level"], title=title, arrows=count, width=width, height=height,
                coveredCells=len(owners), legalAtStart=widths[0], depth=len(widths),
                legalRatio=round(widths[0] / count, 4), paintAccuracy=round(correct / len(owners), 4),
                colors=len(set(inks)), geometry=layout, solution=witness)


def pack():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--subjects", type=Path, default=ROOT / "Tools/ShapesExpansion/subjects.json")
    parser.add_argument("--parts", type=Path, default=ROOT / "Captures/Shapes1000/packed")
    parser.add_argument("--report", type=Path, default=ROOT / "Captures/Shapes1000")
    parser.add_argument("--output", type=Path, default=ROOT / "Assets/_Project/ScriptableObjects/Puzzles/ShapesExpansion.bytes")
    args = parser.parse_args()
    subjects = json.loads(args.subjects.read_text(encoding="utf-8"))["levels"]
    assert [s["level"] for s in subjects] == list(range(51, 1001))
    records, results, geometries = [], [], set()
    for subject in subjects:
        raw = (args.parts / f"{subject['level']:04}.bin").read_bytes()
        result = inspect(raw, subject)
        if result["geometry"] in geometries:
            raise ValueError(f"Repeated puzzle at {subject['level']}")
        geometries.add(result["geometry"])
        records.append(raw)
        results.append(result)
    offset = 6 + (1 + len(records)) * 4
    offsets = [offset]
    for record in records:
        offset += len(record)
        offsets.append(offset)
    archive = b"ASX1" + struct.pack("<H", len(records)) + struct.pack(f"<{len(offsets)}I", *offsets) + b"".join(records)
    for index, subject in enumerate(subjects):
        assert archive[offsets[index]:offsets[index + 1]] == records[index]
    assert len(archive) == offsets[-1]
    args.report.mkdir(exist_ok=True, parents=True)
    (args.report / "expansion-solutions.json").write_text(json.dumps(results, separators=(",", ":")), encoding="utf-8")
    keys = [key for key in results[0] if key not in ("solution", "geometry")]
    with (args.report / "expansion-metrics.csv").open("w", encoding="utf-8", newline="") as file:
        writer = csv.DictWriter(file, fieldnames=keys, extrasaction="ignore")
        writer.writeheader()
        writer.writerows(results)
    for band in [results[:10], *(results[i:i + 100] for i in range(0, len(results), 100)), results[-10:]]:
        means = {key: round(statistics.mean(item[key] for item in band), 3) for key in ("arrows", "depth", "legalRatio", "paintAccuracy")}
        print(band[0]["level"], band[-1]["level"], means)
    print(f"Verified {len(results)} unique puzzles, {sum(r['arrows'] for r in results)} arrows, {len(archive)} bytes.")
    temp = args.output.with_suffix(".tmp")
    temp.write_bytes(archive)
    temp.replace(args.output)


if __name__ == "__main__":
    pack()
