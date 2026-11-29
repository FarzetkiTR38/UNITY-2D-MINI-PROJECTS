"""Build the Color Shift review from the game's logged solutions and native frames."""
import argparse
import csv
from concurrent.futures import ThreadPoolExecutor
import json
from pathlib import Path
import sys

from PIL import Image

HERE = Path(__file__).resolve().parent
SHARED = HERE.parent / "ShapesExpansion"
sys.path.insert(0, str(SHARED))
import review_gallery as shared

ROOT = HERE.parents[1] / "Captures/ColorShift1000"
shared.ROOT = ROOT


def load_rows(preview):
    with (ROOT / "catalog.csv").open(encoding="utf-8-sig", newline="") as file:
        catalog = {int(row["level"]): {k: int(v) for k, v in row.items()} for row in csv.DictReader(file)}
    if list(catalog) != list(range(1, 1001)):
        raise ValueError("The Unity catalog must contain all 1,000 levels")
    rows, proof_keys = [], set()
    for path in sorted((ROOT / "proof").glob("*.csv")):
        key, n, colors, arrows, turns = path.read_text(encoding="utf-8-sig").strip().split(",")
        row = catalog[int(n)]
        if (row["colors"], row["arrows"], row["required_turns"]) != tuple(map(int, (colors, arrows, turns))):
            raise ValueError(f"Playback does not match the catalog at {n}")
        proof_keys.add(key)
        row["gallery_name"] = f"{colors} renk"
        rows.append(row)
    if not rows or len(proof_keys) != 1 or (not preview and [r["level"] for r in rows] != list(catalog)):
        raise ValueError("Expected a single complete matching verification run")
    return rows


def make_previews(row):
    number = row["level"]
    for theme in shared.THEMES:
        basename = f"{number:04}-{theme}"
        path = ROOT / "screens" / f"{basename}.jpg"
        output = ROOT / "thumbs" / f"{basename}.webp"
        with Image.open(path) as screen:
            if screen.size != (540, 960):
                raise ValueError(f"Unexpected native frame at {path}")
            screen.load()
            edge = sum(screen.getpixel((2, screen.height // 2)))
            if (edge > 330) != (theme == "light"):
                raise ValueError(f"Theme mismatch at {path}")
            if not output.exists() or output.stat().st_mtime_ns < path.stat().st_mtime_ns:
                field = screen.crop((0, 100, screen.width, 752))
                field.thumbnail((228, 192), Image.Resampling.LANCZOS)
                field.save(output, quality=87, method=4)


def gallery(rows):
    template = (SHARED / "review-template.html").read_text(encoding="utf-8")
    replacements = {
        "Şekiller": "Renk Değişimi",
        "şekil ara": "renk sayısı ara",
        "arrowswarm.shapes1000.review.v1": "arrowswarm.colorshift1000.review.v1",
        'Başlangıçta açık': 'Gereken dönüş',
        'Çözüm katmanı': 'Dönüş hakkı',
        'arrows-blocked': 'blocked',
        '<label><select id="filter"': '<label>Renk <select id="colors"><option value="all">Tümü</option><option>2</option><option>3</option><option>4</option></select></label><label><select id="filter"',
        "group(r[0])===Number(band))&&": "group(r[0])===Number(band))&&($('colors').value==='all'||r[8]===Number($('colors').value))&&",
        "$('search').oninput=filter;": "$('colors').onchange=filter;$('search').oninput=filter;",
    }
    for old, new in replacements.items():
        template = template.replace(old, new)
    library = [[r["level"], f'Color Shift {r["level"]}', r["arrows"], r["width"], r["height"], r["required_turns"],
                r["budget"], r["gallery_name"], r["colors"]] for r in rows]
    html = template.replace("__SHAPES_ROWS__", json.dumps(library, ensure_ascii=False, separators=(",", ":")))
    output = ROOT / "index.html.tmp"
    output.write_text(html, encoding="utf-8")
    output.replace(ROOT / "index.html")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--preview", action="store_true")
    rows = load_rows(parser.parse_args().preview)
    for d in ("thumbs", "atlases"):
        (ROOT / d).mkdir(exist_ok=True)
    with ThreadPoolExecutor(max_workers=5) as pool:
        list(pool.map(make_previews, rows))
    for page in sorted({(r["level"] - 1) // 50 for r in rows}):
        group = [r for r in rows if (r["level"] - 1) // 50 == page]
        for theme in shared.THEMES:
            shared.atlas(group, page, theme)
    gallery(rows)
    print(f"Verified {len(rows)} real wins and {len(rows) * 2} native game screens")


if __name__ == "__main__":
    main()
