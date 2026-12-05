"""Build the gallery from exact, completed Unity playthroughs and actual rendered frames."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import json
import math
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageStat

HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
ROOT = PROJECT / "Captures/Shapes1000"
THEMES = ("light", "dark")


def read_records(preview, root=ROOT):
    rows = [json.loads(p.read_text(encoding="utf-8-sig")) for p in sorted((root / "records").glob("*.json"))]
    if not rows or (not preview and [r["level"] for r in rows] != list(range(1, 1001))):
        raise ValueError("Expected all 1,000 completed Unity records. Use --preview for a partial run.")
    if len({r["proof"] for r in rows}) != 1:
        raise ValueError("The records belong to different catalog, scene, device or verification versions.")
    manifest_path = root / "catalog.json"
    if not manifest_path.exists() and not preview:
        raise ValueError("Missing Unity catalog verification")
    manifest = {r["level"]: r for r in json.loads(manifest_path.read_text(encoding="utf-8-sig"))} if manifest_path.exists() else {}
    for r in rows:
        n = r["level"]
        if (r["result"] != "PASS" or r["actual_taps"] != r["arrows"] or
                min(r["top_hud_gap_pixels"], r["minimum_side_gap_pixels"], r["bottom_hud_gap_pixels"]) <= 0):
            raise ValueError(f"Invalid gameplay record at {n}")
        m = manifest.get(n, {})
        if m and (m["title"], m["arrows"], m["width"], m["height"]) != (
                r["title"], r["arrows"], r["grid_width"], r["grid_height"]):
            raise ValueError(f"Mismatch between Unity catalog and gameplay at {n}")
    return rows


def make_previews(row, root=ROOT, exact_size=False):
    n = row["level"]
    brightness = []
    for theme in THEMES:
        path = root / row[theme + "_capture"]
        expected = root / "screens" / f"{n:04}-{theme}.jpg"
        if path.resolve() != expected.resolve():
            raise ValueError(f"Unexpected capture {path}")
        with Image.open(path) as full:
            full.load()
            w, h = full.size
            if w < 320 or w >= h or abs(w / h - row["capture_width"] / row["capture_height"]) > .002:
                raise ValueError(f"Unexpected screenshot dimensions at {path}")
            expected_width = min(540, row["capture_width"])
            expected_height = round(expected_width * row["capture_height"] / row["capture_width"])
            if exact_size and ((w, h) != (expected_width, expected_height) or full.format != "JPEG"):
                raise ValueError(f"Unexpected Unity screenshot format or size at {path}")
            brightness.append(ImageStat.Stat(full.crop((1, h // 2 - 5, 4, h // 2 + 6)).convert("L")).mean[0])
            height = (row["board_width_fraction"] * row["capture_width"] +
                      (row["grid_height"] - row["grid_width"]) * row["cell_pixels"]) * w / row["capture_width"]
            half = min(h // 2, math.ceil(height / 2 + w * .018))
            board = full.crop((0, h // 2 - half, w, h // 2 + half))
            board.thumbnail((228, 192), Image.Resampling.LANCZOS)
            thumb = root / "thumbs" / path.with_suffix(".webp").name
            if not thumb.exists() or thumb.stat().st_mtime_ns < path.stat().st_mtime_ns:
                board.save(thumb, quality=86, method=4)
    if brightness[0] - brightness[1] < 55:
        raise ValueError(f"Light and dark capture contrast failed on {n}")


def font(size):
    for name in ("C:/Windows/Fonts/segoeui.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            pass
    return ImageFont.load_default()


def atlas(group, page, theme):
    first = page * 50 + 1
    paper, ink = ("#f3f2ee", "#202f36") if theme == "light" else ("#17252b", "#eff3ef")
    tile_w, tile_h = 221, 194
    sheet = Image.new("RGB", (5 * tile_w, 10 * tile_h), paper)
    draw = ImageDraw.Draw(sheet)
    face = font(13)
    for row in group:
        slot = row["level"] - first
        x, y = slot % 5 * tile_w, slot // 5 * tile_h
        with Image.open(ROOT / "thumbs" / f"{row['level']:04}-{theme}.webp") as pic:
            pic.thumbnail((tile_w - 10, tile_h - 32), Image.Resampling.LANCZOS)
            sheet.paste(pic, (x + (tile_w - pic.width) // 2, y + (tile_h - 28 - pic.height) // 2))
        label = f"{row['level']} · {row['gallery_name']}"
        while draw.textlength(label, font=face) > tile_w - 12:
            label = label[:-2].rstrip() + "…"
        draw.text((x + 6, y + tile_h - 23), label, font=face, fill=ink)
    sheet.save(ROOT / "atlases" / f"{first:04}-{theme}.webp", quality=92, method=4)


def review_names(labels_path=HERE / "review_names_tr.json"):
    translations = {}
    if labels_path.exists():
        translations = json.loads(labels_path.read_text(encoding="utf-8-sig"))
    first_labels = ("Kalp,Penguen,Tavşan,Kelebek,Roket,Kedi,Köpek,Yavru ayı,Tilki,Baykuş,Balık,Kaplumbağa,Balina,"
                    "Yengeç,Civciv,Ördek,Kuğu,Denizatı,Dinozor,Fil,Ahtapot,Denizanası,Arı,Uğur böceği,Yusufçuk,"
                    "Papağan,Tekboynuz,Ejderha,Flamingo,Sincap,Kirpi,Kurbağa,Panda,Rakun,Tukan,Çilek,Ananas,Mantar,"
                    "Ayçiçeği,Lale,Taç,Şato,Çapa,Gitar,Uçan balon,Yelkenli,Dondurma,Çaydanlık,Yel değirmeni,Tavus kuşu")
    for n, label in enumerate(first_labels.split(","), start=1):
        translations.setdefault(str(n), label)
    return translations


def run(preview):
    records = read_records(preview)
    for name in ("thumbs", "atlases"):
        (ROOT / name).mkdir(parents=True, exist_ok=True)
    with ThreadPoolExecutor(max_workers=5) as pool:
        list(pool.map(make_previews, records))
    archived_labels = PROJECT / "Captures/ShapesReadability/work/baseline-review-names.json"
    translations = review_names(archived_labels) if archived_labels.is_file() else review_names()
    library = []
    for row in records:
        item = [row[key] for key in ("level", "title", "arrows", "grid_width", "grid_height",
                                     "blocked_arrows", "dependency_depth")]
        row["gallery_name"] = translations.get(str(row["level"]), row["title"])
        library.append(item + [row["gallery_name"]])
    pages = sorted({(row["level"] - 1) // 50 for row in records})
    for page in pages:
        group = [r for r in records if (r["level"] - 1) // 50 == page]
        for theme in THEMES:
            atlas(group, page, theme)
    data = json.dumps(library, separators=(",", ":"), ensure_ascii=False).replace("<", "\\u003c")
    page = (HERE / "review-template.html").read_text(encoding="utf-8").replace("__SHAPES_ROWS__", data)
    temp = ROOT / "index.html.tmp"
    temp.write_text(page, encoding="utf-8")
    temp.replace(ROOT / "index.html")
    print(f"Verified {len(records)} wins and {len(records) * 2} native screens. Built {len(pages) * 2} atlases.")


if __name__ == "__main__":
    args = argparse.ArgumentParser()
    args.add_argument("--preview", action="store_true", help="Publish the currently completed levels only")
    run(args.parse_args().preview)
