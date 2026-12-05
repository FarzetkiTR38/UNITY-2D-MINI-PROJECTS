// Offline artwork import. sharp loads the SVGs without a browser or online services.
const { readFileSync, mkdirSync } = require('node:fs');
const { join } = require('node:path');
const sharp = require('sharp');
const work = process.argv[2];
if (!work) throw new Error('Provide the folder containing the pinned Iconify JSONs.');
const items = JSON.parse(readFileSync(join(work, 'candidates.json'), 'utf8'));
const sets = new Map();
const output = join(work, 'rasters');
mkdirSync(output, {recursive:true});

async function render(item) {
    if (!sets.has(item.source)) {
        sets.set(item.source, JSON.parse(readFileSync(join(work, item.source + '.json'), 'utf8')));
    }
    const set = sets.get(item.source);
    const icon = set.icons[item.slug];
    if (!icon) throw new Error('Unknown artwork ' + item.slug);
    const width = icon.width || set.width || 16;
    const height = icon.height || set.height || 16;
    let body = icon.body;
    if (item.source === 'icon-park') {
        const [fill, edge, highlight] = item.ink;
        body = body.replace(/#2f88ff/gi, fill).replace(/#000(?:000)?\b/gi, edge)
            .replace(/#fff(?:fff)?\b/gi, highlight).replace(/currentColor/g, edge);
    }
    const destination = join(output, item.source + '--' + item.slug + '.png');
    const svg = '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ' + width + ' ' + height +
        '" width="160" height="160">' + body + '</svg>';
    await sharp(Buffer.from(svg)).png().toFile(destination);
}

(async () => {
    for (let i=0; i<items.length; i+=12) await Promise.all(items.slice(i,i+12).map(render));
    console.log('Rendered ' + items.length + ' distinct source pictograms.');
})().catch(e => { console.error(e.message); process.exitCode=1; });
