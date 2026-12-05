"""Stage clearer Shapes boards and publish a local approval gallery without writing to Assets."""

import argparse
from collections import Counter
import colorsys
import hashlib
import json
from pathlib import Path

from PIL import Image

from pack_verified import STEPS, inspect
from readable_motifs import MOTIF_KEYS, REPLACEMENTS, make_motif
from readability_triage import ALTERNATIVES, ANCHORS, BOXES, CONTOURS, FOCUS_NOTES, USER_FLAGGED
from recognition_review import strong_color_cues
from sample_subjects import sample, quantize


HERE = Path(__file__).resolve().parent
PROJECT = HERE.parents[1]
BASELINE = PROJECT / "Captures/Shapes1000"
GALLERY = PROJECT / "Captures/ShapesReadability"
WORK = GALLERY / "work"
EARLY_REASONS = {
    "replace": "Nesne değişti. Yeni silüetin ayırt edici parçaları birkaç hücre genişliğinde.",
    "redraw": "Dış hat ve iri renk bölgeleri elden geçirildi. Nesnenin ayırt edici parçaları daha belirgin.",
    "contrast": "Mevcut şekil korundu. Büyük renk bölgeleri birbirinden daha net ayrılıyor.",
    "keep": "İncelemede belirgin bulundu. Bölüm mevcut çizimiyle gösteriliyor.",
}
DISCARD_ALTERNATIVES = {
    'beer-mug', 'bottle-with-popping-cork', 'syringe', 'pill', 'toilet', 'x-ray', 'soccer-ball',
    'baseball', 'volleyball', 'coin', 'road-one', 'handwashing', 'bomb', 'anatomical-heart', 'afro-pick',
    'wastebasket', 'broken-chain', 'chequered-flag', 'window', 'coconut',
}
PRIORITY_CONTOURS = {
    79, 81, 82, 86, 88, 91, 93, 97, 98, 109, 127, 136, 146, 150, 184, 188, 205, 235, 244, 255, 269, 287, 307,
    359, 379, 385, 424, 446, 476, 494, 525, 562, 563, 586, 596, 623, 629,
    635, 668, 689, 743, 749, 752, 765, 780, 786, 790, 797, 839, 847, 865,
    870, 876, 922, 938, 980, 982, 983, 999,
}
SECOND_PASS = {
    140:'round-yin-yang', 729:'rotary-phone', 734:'toy-locomotive', 921:'log-and-hatchet',
    942:'frog-on-lily-pad', 950:'salmon-sushi-pair', 956:'garden-radishes',
    959:'barn-and-silo', 962:'stacked-waffles', 967:'camping-backpack',
}


def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def baseline_source(archived, current):
    path = WORK / archived
    return path if path.is_file() else HERE / current


def write(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    temp = path.with_suffix(path.suffix + ".tmp")
    temp.write_text(json.dumps(data, ensure_ascii=False, separators=(",", ":")), encoding="utf-8")
    temp.replace(path)


def signature(rows):
    return tuple(''.join('.' if cell == '.' else '#' for cell in row) for row in rows)


def next_alternative(used_titles, used_masks, alternatives):
    for candidate in alternatives:
        if candidate["title"].casefold() in used_titles or signature(candidate["rows"]) in used_masks:
            continue
        yield candidate


def local_artwork():
    for source, name in ALTERNATIVES:
        slug = source.split('/')[1]
        if slug in DISCARD_ALTERNATIVES:
            continue
        raster = BASELINE / "work/rasters" / (source.replace('/', '--', 1) + '.png')
        if not raster.is_file():
            raster = WORK / "rasters" / raster.name
        if not raster.is_file():
            raise FileNotFoundError(f'Render the selected illustration before staging: {source}')
        with Image.open(raster) as original:
            sampled = sample(original.convert('RGBA'), 240)
        if sampled is None:
            continue
        pixels, mask = sampled
        if mask.sum() < 130 or min(mask.shape) < 9:
            continue
        if mask.mean() > .87 and slug != 'window':
            continue
        cells, palette = quantize(pixels, mask)
        rows = [''.join('.' if ink < 0 else str(ink) for ink in row) for row in cells]
        yield dict(title=slug.replace('-', ' ').title(), title_tr=name,
                   rows=rows, palette=palette, source=source)


def visual_contrast(subject):
    """Increase separation of existing significant paint regions, preserving their position and hue."""
    colors = [tuple(int(code[i:i+2], 16)/255 for i in (1, 3, 5)) for code in subject['palette']]
    counts = Counter(''.join(subject['rows']))
    order = sorted(range(len(colors)), key=lambda i: counts[str(i)], reverse=True)
    result = list(colors)
    neutral = all(colorsys.rgb_to_hsv(*rgb)[1] < .19 for rgb in colors)
    for number, index in enumerate(order):
        hue, saturation, value = colorsys.rgb_to_hsv(*colors[index])
        if neutral:
            hue, saturation = .61, .29 if value > .58 else .44
        elif saturation < .2 and number > 0:
            hue = colorsys.rgb_to_hsv(*colors[order[0]])[0]
        saturation = min(.92, saturation * 1.34 + (.12 if saturation > .16 else .03))
        # Preserve light/dark anatomy such as eye patches and doors. Bright adjacent regions
        # get different chroma, avoiding three similarly pale grays after light-theme remapping.
        value = min(.95, max(.25, (value - .52) * 1.28 + .54))
        candidate = colorsys.hsv_to_rgb(hue, saturation, value)
        if number and counts[str(index)] >= 6:
            closest = min(sum((a-b)**2 for a,b in zip(candidate, result[other])) for other in order[:number])
            if closest < .045:
                primary = max(result[order[0]])
                candidate = colorsys.hsv_to_rgb(hue, max(.26, saturation), min(.94, value+.21) if primary < .61 else max(.29, value-.24))
        result[index] = candidate
    palette = ['#' + ''.join(f'{round(c*255):02X}' for c in rgb) for rgb in result]
    if len(set(palette)) != len(palette):
        return subject['palette']
    return palette


def staged_subject(subject, level):
    rows = subject['rows']
    return {**subject, 'level':level, 'width':len(rows[0]), 'height':len(rows)}


def candidates(old):
    """Choose original redraws first, then additional subjects and palette-only repairs."""
    old_names = {item['title'].casefold() for item in old}
    old_masks = {signature(item['rows']) for item in old}
    used_masks = set(old_masks)
    used_titles = set(old_names)
    choices = {}
    counts = Counter()
    def accept(level, proposal, mode):
        choices[level] = (staged_subject(proposal, level), mode)
        used_masks.add(signature(proposal['rows']))
        used_titles.add(proposal['title'].casefold())
        counts[proposal.get('slug', proposal['title'])] += 1

    assert set(REPLACEMENTS) == USER_FLAGGED and not (set(SECOND_PASS) & ANCHORS)
    for level, key in sorted((REPLACEMENTS | SECOND_PASS).items()):
        proposal = make_motif(key)
        # Match the old title only when redrawing the object named at this exact slot.
        old_row = old[level-51]
        if proposal['title'].casefold() in used_titles and proposal['title'].casefold() != old_row['title'].casefold():
            proposal = {**proposal, 'title':proposal['title'] + ' Study'}
        same_subject = level == 140 or proposal['title'].casefold() == old_row['title'].casefold()
        accept(level, proposal, 'redraw' if same_subject else 'replace')

    risk = sorted((BOXES | CONTOURS) - ANCHORS - set(choices))
    alternatives = list(local_artwork())
    for key in MOTIF_KEYS:
        if counts[key]:
            continue
        proposal = make_motif(key)
        matching = next((number for number in risk if
                         old[number-51]['title'].casefold() == proposal['title'].casefold()), None)
        if matching:
            accept(matching, proposal, 'redraw')
        else:
            alternatives.insert(0, proposal)
    # Give the strongest replacement subjects to indistinct contours and boxes
    # throughout the campaign, instead of spending the whole pool in early levels.
    bands = {number: sorted(set(n for n in risk if number <= n < number+50) - set(choices),
                            key=lambda n: (n not in PRIORITY_CONTOURS, n not in BOXES, n))
             for number in range(51, 1001, 50)}
    queue = [levels[i] for i in range(max(map(len, bands.values()))) for levels in bands.values() if i < len(levels)]
    priority = sorted((PRIORITY_CONTOURS & set(risk)) - set(choices))
    for level in priority + [n for n in queue if n not in PRIORITY_CONTOURS]:
        eligible = list(next_alternative(used_titles, used_masks, alternatives))
        if not eligible:
            break
        primary = old[level-51]
        def distance(item):
            return (not item['source'].startswith('authored-shapes/'),
                    abs(len(item['rows']) - primary['height']), item['title'])
        accept(level, min(eligible, key=distance), 'replace')

    for level in risk:
        if level in choices:
            continue
        subject = old[level-51]
        if len(subject['palette']) < 2:
            continue
        palette = visual_contrast(subject)
        if palette != subject['palette']:
            accept(level, {**subject, 'palette':palette}, 'contrast')
    return choices


def stage():
    previous = read(baseline_source("baseline-subjects.json", "subjects.json"))["levels"]
    choices = candidates(previous)
    data = {"version":1,"levels":[choices.get(s['level'], (s, 'keep'))[0] for s in previous]}
    write(WORK / "proposed-subjects.json", data)
    write(WORK / "changes.json", {str(level): mode for level, (_, mode) in choices.items()})
    write(WORK / "new-layouts.json", {"version":1, "levels":[value for value, mode in choices.values() if mode != 'contrast']})
    parts = WORK / 'parts'
    parts.mkdir(parents=True, exist_ok=True)
    for level, (subject, mode) in choices.items():
        if mode == 'contrast':
            raw = (BASELINE / 'packed' / f'{level:04}.bin').read_bytes()
            (parts / f'{level:04}.bin').write_bytes(repaint(raw, previous[level-51], subject))
    print('Design candidates', Counter(mode for _, mode in choices.values()), flush=True)


def artwork_manifest():
    """List the local source illustrations for the existing offline rasterizer."""
    from subject_selection import item

    sources = []
    for key, _ in ALTERNATIVES:
        source, slug = key.split('/', 1)
        if slug not in DISCARD_ALTERNATIVES:
            sources.append(item(source, '', slug))
    write(WORK / 'candidates.json', sources)


def repaint(raw, old, new):
    """Keep the verified exit order and arrow geometry when only color needs work."""
    data = bytearray(raw)
    art = {(x, y): old['palette'][int(ink)] for y, row in enumerate(old['rows'])
           for x, ink in enumerate(row) if ink != '.'}
    width, _, _, original = board(raw, old)
    arrows = [(color, {(index % width, index // width) for index in points}) for color, *points in original]
    colors = [color for color, _ in arrows]
    cues = sorted(strong_color_cues(art), key=lambda region: len(region[1]))
    reserved = set()
    for color, region in cues:
        expected = old['palette'].index(color)
        retained = set().union(*(points for index, (_, points) in enumerate(arrows) if colors[index] == expected))
        if len(region & retained) >= len(region) * .62:
            reserved.update(index for index, (_, points) in enumerate(arrows)
                            if colors[index] == expected and len(points & region) >= len(points) * .55)
            continue
        while len(region & retained) < len(region) * .62:
            fitting = [(len(points & region) / len(points), len(points & region), index)
                       for index, (_, points) in enumerate(arrows)
                       if index not in reserved and colors[index] != expected and len(points & region) >= 3]
            if not fitting or max(fitting)[0] < .5:
                break
            index = max(fitting)[2]
            colors[index] = expected
            reserved.add(index)
            retained |= arrows[index][1]
    offset = 1 + data[0] + 3
    for color in colors:
        data[offset:offset+3] = bytes.fromhex(new['palette'][color][1:])
        offset += 6 + (data[offset+3]+2)//4
    assert offset == len(data)
    return data


def board(data, subject):
    """Decode the exact verified paths to top-origin indices for the browser."""
    offset = 1 + data[0]
    width, height, count = data[offset:offset+3]
    offset += 3
    palette = subject['palette']
    arrows = []
    for _ in range(count):
        color = '#' + data[offset:offset+3].hex().upper()
        steps, x, y = data[offset+3:offset+6]
        offset += 6
        paths = [palette.index(color), (height-1-y)*width+x]
        for index in range(steps-1):
            direction = (data[offset+index//4] >> (2*(index % 4))) & 3
            dx, dy = STEPS[direction]
            x, y = x+dx, y+dy
            paths.append((height-1-y)*width+x)
        offset += (steps+2)//4
        arrows.append(paths)
    return [width, height, palette, arrows]


def review_row(before, active, mode, names, raw):
    level = before['level']
    label = names.get(str(level), before['title'])
    note = ' '.join(filter(None, [FOCUS_NOTES.get(level), EARLY_REASONS[mode]]))
    result = dict(id=level, name=active.get('title_tr', label), old=label, note=note,
                  focus=level in REPLACEMENTS or level in ANCHORS and level <= 100, mode=mode)
    if mode != 'keep':
        result['board'] = board(raw, active)
    return result


def render_review(rows, output, capture=None):
    payload = json.dumps(rows, ensure_ascii=False, separators=(',', ':')).replace('<', '\\u003c')
    template = (HERE / "readable-review.html").read_text(encoding='utf-8')
    html = template.replace('__READABLE_CATALOG__', payload)
    html = html.replace('__READABLE_CAPTURE_METADATA__', json.dumps(capture))
    temp = output.with_suffix('.tmp')
    temp.write_text(html, encoding='utf-8')
    temp.replace(output)


def publish():
    old = read(baseline_source("baseline-subjects.json", "subjects.json"))["levels"]
    staged = read(WORK / "proposed-subjects.json")["levels"]
    modes = read(WORK / "changes.json")
    names = read(baseline_source("baseline-review-names.json", "review_names_tr.json"))
    parts = WORK / "parts"
    effective, gallery_rows, stats = [], [], []
    used_geometry, titles = set(), set()
    for before, proposed in zip(old, staged, strict=True):
        assert before['level'] == proposed['level']
        level = before['level']
        mode = modes.get(str(level),'keep')
        generated = (parts / f'{level:04}.bin').exists()
        if mode != 'keep' and not generated:
            raise ValueError(f'Candidate {level} failed to produce an auditable board')
        active = proposed if mode != 'keep' else before
        raw = ((parts if mode != 'keep' else BASELINE / 'packed') / f'{level:04}.bin').read_bytes()
        result = inspect(raw, active)
        if result['geometry'] in used_geometry or active['title'].casefold() in titles:
            raise ValueError(f'Repeated board or title at {level}')
        used_geometry.add(result['geometry'])
        titles.add(active['title'].casefold())
        effective.append(active)
        gallery_rows.append(review_row(before, active, mode, names, raw))
        stats.append({**result, 'mode':mode, 'partSha256':hashlib.sha256(raw).hexdigest()})
    assert [r['id'] for r in gallery_rows] == list(range(51,1001))
    assert all(modes.get(str(level),'keep') == 'keep' for level in ANCHORS)
    assert all(gallery_rows[level-51].get('board') for level in REPLACEMENTS)
    write(WORK / "approved-candidate-subjects.json", {"version":1, "levels":effective})
    write(WORK / "proposal-verification.json", stats)
    if not (GALLERY / "runtime-verification.txt").exists():
        render_review(gallery_rows, GALLERY / "index.html")
    print(f"Reviewed {len(gallery_rows)} boards, {sum(r['arrows'] for r in stats)} solved arrows.",
          Counter(r['mode'] for r in stats), flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    actions = {'artwork':artwork_manifest, 'stage':stage, 'publish':publish}
    parser.add_argument('action', choices=actions)
    actions[parser.parse_args().action]()
