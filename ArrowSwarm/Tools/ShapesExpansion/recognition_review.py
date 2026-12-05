"""Flag Shapes boards for an image-only review before Unity integration.

The metrics measure geometry and artwork preservation. They do not identify a
subject or replace testing whether someone can name it from the preview.
"""

import argparse
from collections import Counter
from hashlib import sha256
import json
from pathlib import Path

from pack_verified import STEPS


SCALE = 32
WEIGHTS = {
    "filled_box": 2,
    "plain_outline": 2,
    "thin_cues": 1,
    "fragmented": 1,
    "near_duplicate": 2,
    "lost_color_cues": 2,
    "low_paint_fidelity": 1,
}


def components(cells):
    pending = set(cells)
    while pending:
        start = pending.pop()
        group, frontier = {start}, [start]
        while frontier:
            x, y = frontier.pop()
            for dx, dy in STEPS:
                point = x + dx, y + dy
                if point in pending:
                    pending.remove(point)
                    group.add(point)
                    frontier.append(point)
        yield group


def outline_bits(cells, width, height, mirrored=False):
    ratio = SCALE / max(width, height)
    sw, sh = max(1, round(width * ratio)), max(1, round(height * ratio))
    left, top = (SCALE - sw) // 2, (SCALE - sh) // 2
    result = 0
    for y in range(sh):
        for x in range(sw):
            sx = int((x + .5) * width / sw)
            sy = int((y + .5) * height / sh)
            if (sx, sy) in cells:
                px = sw - 1 - x if mirrored else x
                result |= 1 << ((top + y) * SCALE + left + px)
    return result


def read_paint(data, subject):
    """Read the actual whole-arrow colors from a single CampaignWriter record."""
    offset = 1 + data[0]
    width, height, count = data[offset:offset + 3]
    if (width, height) != (subject["width"], subject["height"]):
        raise ValueError(f"Grid mismatch at level {subject['level']}")
    if data[1:offset].decode("utf-8") != subject["title"]:
        raise ValueError(f"Title mismatch at level {subject['level']}")
    offset += 3
    paint = {}
    for _ in range(count):
        color = "#" + data[offset:offset + 3].hex().upper()
        length, x, y = data[offset + 3:offset + 6]
        offset += 6
        for step in range(length):
            point = x, height - 1 - y
            if point in paint:
                raise ValueError(f"Overlapping arrows at level {subject['level']}")
            paint[point] = color
            if step + 1 < length:
                direction = (data[offset + step // 4] >> (2 * (step % 4))) & 3
                dx, dy = STEPS[direction]
                x, y = x + dx, y + dy
        offset += (length + 2) // 4
    if offset != len(data):
        raise ValueError(f"Unexpected record size at level {subject['level']}")
    return paint


def strong_color_cues(art):
    """Find contiguous smaller paint regions with visibly different adjacent ink."""
    by_color = {}
    for point, color in art.items():
        by_color.setdefault(color, set()).add(point)
    rgb = {color: bytes.fromhex(color.lstrip("#")) for color in by_color}
    candidates = []
    for color, cells in by_color.items():
        for region in components(cells):
            if not 3 <= len(region) <= len(art) * .35:
                continue
            contacts = Counter(art.get((x + dx, y + dy)) for x, y in region for dx, dy in STEPS)
            contrast = sum(contacts[neighbor] for neighbor in contacts if neighbor not in (None, color)
                           and sum((left - right) ** 2 for left, right in zip(rgb[color], rgb[neighbor])) >= 55 ** 2)
            if contrast >= max(2, len(region) * .3):
                candidates.append((color, region))
    return candidates


def describe(subject, data=None):
    """Report outline, narrow cell features and color cues for one board."""
    width, height = subject["width"], subject["height"]
    if len(subject["rows"]) != height or any(len(row) != width for row in subject["rows"]):
        raise ValueError(f"Malformed artwork grid at level {subject['level']}")
    art = {(x, y): subject["palette"][int(ink)].upper() for y, row in enumerate(subject["rows"])
           for x, ink in enumerate(row) if ink != "."}
    if not art:
        raise ValueError(f"Empty artwork at level {subject['level']}")
    paint = read_paint(data, subject) if data is not None else None
    if paint is not None and art.keys() != paint.keys():
        raise ValueError(f"Artwork and arrow footprint differ at level {subject['level']}")

    area = len(art)
    fill = area / (width * height)
    components_by_size = sorted(map(len, components(art)), reverse=True)
    cores = {(x + dx, y + dy) for x, y in art
             if (x + 1, y) in art and (x, y + 1) in art and (x + 1, y + 1) in art
             for dx, dy in ((0, 0), (0, 1), (1, 0), (1, 1))}
    thin_fraction = (area - len(cores)) / area
    oval = {(x, y) for y in range(height) for x in range(width)
            if ((x + .5) / width - .5) ** 2 + ((y + .5) / height - .5) ** 2 <= .25}
    oval_match = len(oval.intersection(art)) / len(oval.union(art))
    cues = strong_color_cues(art)
    flags = []
    if fill >= .86:
        flags.append("filled_box")
    if max(fill, oval_match) >= .83 and not any(len(region) >= area * .07 for _, region in cues):
        flags.append("plain_outline")
    if thin_fraction >= .13:
        flags.append("thin_cues")
    if sum(components_by_size[1:]) >= area * .09:
        flags.append("fragmented")
    result = dict(level=subject["level"], title=subject["title"], fill=round(fill, 3),
                  ovalMatch=round(oval_match, 3), thinFraction=round(thin_fraction, 3),
                  components=len(components_by_size), colorCues=len(cues), flags=flags)
    if paint is not None:
        fidelity = sum(paint[pt] == color for pt, color in art.items()) / area
        recall = [sum(paint[pt] == color for pt in region) / len(region) for color, region in cues]
        result.update(paintFidelity=round(fidelity, 3), lostColorCues=sum(value < .6 for value in recall))
        if result["lostColorCues"]:
            flags.append("lost_color_cues")
        if fidelity < .80:
            flags.append("low_paint_fidelity")
    return result, outline_bits(art, width, height), outline_bits(art, width, height, mirrored=True)


def review(subjects, parts=None):
    """Prioritize blind checks with risk flags and nearest actual silhouettes."""
    descriptions = [describe(subject, (parts / f"{subject['level']:04}.bin").read_bytes() if parts else None)
                    for subject in subjects]
    levels = [result for result, _, _ in descriptions]
    if len({result["level"] for result in levels}) != len(levels):
        raise ValueError("Repeated level number in review subjects")
    for result, outline, _ in descriptions:
        nearest, score = None, 0
        for other, original, mirrored in descriptions:
            if other is result:
                continue
            similarity = max((outline & mask).bit_count() / (outline | mask).bit_count()
                             for mask in (original, mirrored))
            if similarity > score:
                nearest, score = other["level"], similarity
        result.update(nearestLevel=nearest, silhouetteSimilarity=round(score, 3))
        if score >= .89:
            result["flags"].append("near_duplicate")
        # A full-color visually distinctive feature can rescue even a plain outline.
        result["priority"] = sum(WEIGHTS[flag] for flag in result["flags"])
    return levels


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--subjects", type=Path, required=True)
    parser.add_argument("--parts", type=Path, help="CampaignWriter record directory")
    parser.add_argument("--output", type=Path, help="JSON file, or omit for stdout")
    args = parser.parse_args()
    levels = review(json.loads(args.subjects.read_text(encoding="utf-8-sig"))["levels"], args.parts)
    blind_order = sorted(levels, key=lambda row: (-row["priority"], sha256(str(row["level"]).encode()).digest()))
    data = json.dumps(dict(levels=levels, blindReviewOrder=[row["level"] for row in blind_order]),
                      ensure_ascii=False, separators=(",", ":"))
    if args.output:
        args.output.write_text(data + "\n", encoding="utf-8")
    else:
        print(data)


if __name__ == "__main__":
    main()
