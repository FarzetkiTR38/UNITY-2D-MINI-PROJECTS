# Shapes artwork for levels 51–1000

The committed `subjects.json` contains the artwork for the 950 playable boards.
`Assets/_Project/ScriptableObjects/Puzzles/ShapesExpansion.bytes` contains their
verified arrow routes. Each artwork entry stores its drawing, palette, tightly
cropped mask, and source illustration ID. Rows are ordered top to bottom.
A period marks an empty cell. Each digit is an index into that level's palette.
Neither SVG rendering nor a font is needed to build the game.

669 masks derive from Microsoft's [Fluent Emoji](https://github.com/microsoft/fluentui-emoji)
under the MIT license, 192 derive from ByteDance's [IconPark](https://github.com/bytedance/IconPark)
under Apache 2.0, and 89 are original Shapes artwork. The notices, full source licenses and adaptation notice ship in
`Assets/StreamingAssets/ShapesArtworkNotices.txt`.

## Approved silhouette revision

The 267 revised levels occupy their original slots. The first 50 levels live in
separate PuzzleLevel assets. The 154 color revisions preserve the established
arrow routes and reuse their original records as the input to repainting.
`Captures/ShapesReadability/work/applied-parts` contains the verified release
records. Use that directory with `pack_verified.py --parts` to reproduce the
release package byte for byte. A fresh layout from the same mask can give a
different route.

The approval preview can be rebuilt from the archived inputs in
`Captures/ShapesReadability/work`. The previous artwork, labels and packed
campaign are versioned in commit `98b11df2`. The current game-view publication
uses `publish_readable_unity.py`.

## Regenerating the original masks

Start in the Unity project directory with Python, Pillow, NumPy and Node with
`sharp` available. The checked source was authored with Pillow 13.0.0,
NumPy 2.3.5 and sharp 0.35.5. Download the two pinned source files into the
working directory with the indicated local names. The importer checks both hashes.

| Local name | Source |
| --- | --- |
| `fluent-flat.json` | [Fluent Emoji Flat JSON](https://raw.githubusercontent.com/iconify/icon-sets/91cddda5881a81d7bb535b0a6b24f72ce966d486/json/fluent-emoji-flat.json) |
| `icon-park.json` | [IconPark JSON](https://raw.githubusercontent.com/iconify/icon-sets/91cddda5881a81d7bb535b0a6b24f72ce966d486/json/icon-park.json) |

```powershell
python Tools/ShapesExpansion/subject_selection.py Captures/Shapes1000/work
node Tools/ShapesExpansion/render_subjects.cjs Captures/Shapes1000/work
python Tools/ShapesExpansion/sample_subjects.py Captures/Shapes1000/work Captures/Shapes1000/work/original-subjects.json
```

The importer drops tiny disconnected marks and duplicate masks. Nine thin drawings
need a slight edge expansion to support ordinary arrow starts. The sampler also
exports contact sheets, with at most 100 subjects per page, in the working directory.
The playable boards are built and tested separately from these drawings.

## Turkish gallery labels

`review_names_tr.json` maps level numbers to Turkish names. The gallery uses
locally authored labels and labels from [Unicode CLDR](https://github.com/unicode-org/cldr-json).
Their license is in `ReviewNamesLicense.txt`. To regenerate the original mapping, save
[Turkish annotations](https://raw.githubusercontent.com/unicode-org/cldr-json/7d2b9cb11cec08f4d333ad73209deb3df0711c3b/cldr-json/cldr-annotations-full/annotations/tr/annotations.json)
as `tr-annotations.json` and [Turkish derived annotations](https://raw.githubusercontent.com/unicode-org/cldr-json/7d2b9cb11cec08f4d333ad73209deb3df0711c3b/cldr-json/cldr-annotations-derived-full/annotationsDerived/tr/annotations.json)
as `tr-annotations-derived.json` beside the working SVG collections. Then run
`python Tools/ShapesExpansion/review_names.py Captures/Shapes1000/work`.
