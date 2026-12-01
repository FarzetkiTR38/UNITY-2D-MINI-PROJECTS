"""Measure and preview the Defense HUD rim over existing Unity Game View frames."""

import argparse
import colorsys
from hashlib import sha256
import json
from pathlib import Path
import re

import numpy as np
from PIL import Image, ImageDraw, ImageFilter


ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "Captures/DefenseBackdropClarity/native"
GALLERY = ROOT / "Captures/DefenseHudReview"
CATALOG = ROOT / "Assets/_Project/ScriptableObjects/DefenseThemeCatalog.asset"
HEIGHTS = (1920, 2400)
WIDTH = 1080
# These two crops contain the native HUD frames at both captured heights.
BAND = 244


def catalog_rows():
    catalog = CATALOG.read_text(encoding="utf-8")
    classic, step = (int(re.search(rf"\b_{name}: (\d+)", catalog)[1])
                     for name in ("classicLevels", "levelsPerTheme"))
    for slot, block in enumerate(re.split(r"\n  - _id: ", catalog)[1:]):
        key = block.splitlines()[0]
        name = re.search(r"^    _displayName: (.+)$", block, re.M)[1]
        if name.startswith('"'):
            name = re.sub(r"\\(?:x([0-9A-Fa-f]{2})|u([0-9A-Fa-f]{4}))",
                          lambda match: chr(int(match[1] or match[2], 16)), name[1:-1])
        rim = tuple(float(value) for value in re.search(
            r"_rim: \{r: ([\d.eE-]+), g: ([\d.eE-]+), b: ([\d.eE-]+), a: 1\}", block).groups())
        softening = re.search(r"^    _rimSoftening: ([\d.]+)$", block, re.M)
        yield {"id": key, "name": name, "level": classic + 1 + slot * step, "span": step,
               "hue": colorsys.rgb_to_hsv(*rim)[0], "softening": float(softening[1]) if softening else 0}


def frame_path(row, height):
    return SOURCE / str(height) / f"level-{row['level']:03}-{row['id']}.png"


def bands(image):
    return np.concatenate((image[:BAND], image[-BAND:]))


def hsv_bytes(rgb):
    return np.asarray(Image.fromarray(rgb).convert("HSV"), dtype=np.float32) / 255


def hue_distance(hue, target):
    return np.abs((hue - target + .5) % 1 - .5)


def lightness(rgb):
    srgb = np.asarray(rgb, dtype=np.float32) / 255
    linear = np.where(srgb < .04045, srgb / 12.92, ((srgb + .055) / 1.055) ** 2.4)
    luminance = linear @ np.array([.2126, .7152, .0722])
    return np.where(luminance > .008856, 116 * np.cbrt(luminance) - 16, 903.3 * luminance)


def read_bands(rows, height):
    captures = []
    for row in rows:
        with Image.open(frame_path(row, height)) as frame:
            if frame.size != (WIDTH, height):
                raise ValueError(f"Unexpected capture size for {frame.filename}")
            captures.append(bands(np.asarray(frame.convert("RGB"))))
    return captures


def support_mask(rows, captures):
    """Locate the repeated, theme-matching chrome across 31 different backgrounds."""
    matches = np.zeros((2 * BAND, WIDTH), dtype=np.uint8)
    for row, capture in zip(rows, captures, strict=True):
        h, s, v = hsv_bytes(capture).transpose(2, 0, 1)
        matches += (hue_distance(h, row["hue"]) <= .052) & (s >= .14) & (v > .51)
    # Use the native fixed-width frames at both heights. Preserve the interiors
    # even where a caption happens to share the tint of its surrounding rim.
    guard = Image.new("L", (WIDTH, BAND))
    draw = ImageDraw.Draw(guard)
    draw.rounded_rectangle((66, 22, 1013, 229), radius=72, fill=255)
    draw.rounded_rectangle((88, 43, 992, 201), radius=55, fill=0)
    border = np.asarray(guard) > 0
    draw.rounded_rectangle((838, 56, 970, 190), radius=36, fill=255)
    draw.rounded_rectangle((853, 70, 956, 173), radius=25, fill=0)
    eligible = np.concatenate((np.asarray(guard) > 0, border[::-1]))
    mask = (matches >= 23) & eligible
    # A one-pixel feather keeps antialiased edge pixels from showing a hard step.
    matte = Image.fromarray(mask.astype(np.uint8) * 255).filter(ImageFilter.GaussianBlur(.8))
    return mask, np.asarray(matte, dtype=np.float32) / 255 * eligible


def proposal_strength(rim_lightness):
    # Preserve the light-look artwork. The palest rims get up to 11% attenuation
    # with smaller changes on the borderline. All other frames stay pixel-identical.
    if rim_lightness < 76:
        return 0
    return round(min(.11, .040 + .0065 * (rim_lightness - 76)), 3)


def swatch(pixel_sample):
    values = lightness(pixel_sample)
    ranked = np.argsort(values)
    rgb = pixel_sample[ranked[int(.65 * (len(ranked) - 1))]]
    return "#" + "".join(f"{value:02x}" for value in rgb)


def simulate(before, row, matte, amount):
    if amount == 0:
        return before.copy()
    h, s, v = hsv_bytes(before).transpose(2, 0, 1)
    # Weight low-confidence mixed edge pixels without tinting neighboring UI or scenery.
    weight = matte * np.clip((.075 - hue_distance(h, row["hue"])) / .029, 0, 1)
    weight *= np.clip((s - .09) / .14, 0, 1) * np.clip((v - .48) / .18, 0, 1)
    rgb = before.astype(np.float32)
    peak = rgb.max(axis=2, keepdims=True)
    # Reduce value gently and make the brightest chroma a little less fluorescent.
    softened = rgb + (peak - rgb) * (.60 * amount)
    after = np.rint(rgb * (1 - weight[:, :, None]) + softened * (1 - amount) * weight[:, :, None])
    return after.astype(np.uint8)


def save_preview(row, height, before, after):
    folder = GALLERY / "sim" / str(height)
    folder.mkdir(parents=True, exist_ok=True)
    with Image.open(frame_path(row, height)) as image:
        source = np.asarray(image.convert("RGB"))
    if not np.array_equal(bands(source), before):
        raise ValueError(f"Source changed during analysis: {row['id']}")
    proposal = source.copy()
    proposal[:BAND], proposal[-BAND:] = after[:BAND], after[BAND:]
    Image.fromarray(proposal).save(folder / f"{row['id']}.webp", lossless=True, method=3)
    return sha256(frame_path(row, height).read_bytes()).hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--measure", action="store_true", help="Report all 31 measured accents before rendering")
    args = parser.parse_args()
    rows = list(catalog_rows())
    if len(rows) != 31 or len({r["id"] for r in rows}) != 31:
        raise ValueError("Expected all 31 authored Defense themes.")
    GALLERY.mkdir(parents=True, exist_ok=True)
    captures = {height: read_bands(rows, height) for height in HEIGHTS}
    masks = {height: support_mask(rows, captures[height]) for height in HEIGHTS}
    for height, (mask, _) in masks.items():
        if not (40000 < mask.sum() < 120000):
            raise ValueError(f"Unexpected rim mask area at 1080×{height}: {mask.sum()}")
    results = []
    for index, row in enumerate(rows):
        sampled = [
            float(np.percentile(lightness(captures[height][index][masks[height][0]]), 65))
            for height in HEIGHTS
        ]
        bright = sum(sampled) / len(sampled)
        amount = proposal_strength(bright)
        result = {key: value for key, value in row.items() if key not in ("hue", "softening")}
        result.update(before=round(bright, 1), strength=round(amount * 100, 1), versions={})
        if args.measure:
            results.append(result)
            continue
        measured_after = []
        for height in HEIGHTS:
            mask, matte = masks[height]
            baseline = captures[height][index]
            modified = simulate(baseline, row, matte, amount)
            changes = np.any(baseline != modified, axis=2)
            if (amount > 0) != bool(changes.any()) or np.any(changes & (matte == 0)):
                raise ValueError(f"Inconsistent color change for {row['id']} at {height}")
            if changes[84:159, 867:944].any():
                raise ValueError(f"Pause glyph changed on {row['id']} at {height}")
            if height == HEIGHTS[0]:
                result["swatches"] = [swatch(sample[mask]) for sample in (baseline, modified)]
            measured_after.append(float(np.percentile(lightness(modified[mask]), 65)))
            src = frame_path(row, height)
            digest = save_preview(row, height, baseline, modified) if amount else sha256(src.read_bytes()).hexdigest()
            result["versions"][height] = {
                "original": "../DefenseBackdropClarity/native/" + str(height) + "/" + src.name,
                "proposal": f"sim/{height}/{row['id']}.webp" if amount else
                "../DefenseBackdropClarity/native/" + str(height) + "/" + src.name,
                "pixels": int(changes.sum()), "baselineSha256": digest,
            }
        result["after"] = round(sum(measured_after) / len(measured_after), 1)
        results.append(result)
    for row in sorted(results, key=lambda item: item["before"], reverse=True):
        print(f"{row['level']:3} {row['id']:12} L* {row['before']:4.1f}   {row['strength']:4.1f}% "
              f"{row.get('after', '')}")
    if not args.measure:
        payload = json.dumps(results, ensure_ascii=False, indent=2)
        (GALLERY / "themes.json").write_text(payload, encoding="utf-8")
        draft = GALLERY / "index.tmp"
        draft.write_bytes(Path(__file__).with_name("index.html").read_bytes())
        draft.replace(GALLERY / "index.html")


if __name__ == "__main__":
    main()
