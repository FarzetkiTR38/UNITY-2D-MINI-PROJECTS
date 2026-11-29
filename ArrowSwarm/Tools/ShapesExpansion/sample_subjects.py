"""Turn source artwork into numbered, orthogonally playable color masks."""
import argparse
import json
import math
from collections import Counter
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

from subject_selection import stable_key
from subject_repairs import SUBJECTS, thicken

NEIGHBORS = ((0, 1), (1, 0), (0, -1), (-1, 0))
EARLY = ['avocado', 'crocodile', 'ferris-wheel', 'cupcake', 'violin', 'koala',
         'hot-air-balloon', 'croissant', 'accordion', 'lighthouse', 'octopus']


def components(mask):
    todo = {tuple(p) for p in np.argwhere(mask)}
    while todo:
        first = todo.pop()
        group, pending = [first], [first]
        while pending:
            y,x = pending.pop()
            for dy,dx in NEIGHBORS:
                cell = y+dy,x+dx
                if cell in todo:
                    todo.remove(cell); group.append(cell); pending.append(cell)
        yield group


def sample(image, wanted):
    alpha = image.getchannel('A')
    bounds = alpha.point(lambda x: 255 if x > 105 else 0).getbbox()
    if not bounds: return None
    image = image.crop(bounds)
    alpha = np.asarray(image.getchannel('A'))
    # Broad forms need fewer cells than a flute or a windmill with open sails.
    area_at_unit = float((alpha > 100).sum()) / max(image.size)**2
    side = max(17, min(24, round(math.sqrt(wanted / area_at_unit))))
    size = tuple(max(1,round(d*side/max(image.size))) for d in image.size)
    if min(size) < 5: return None
    mini = image.resize(size,Image.Resampling.LANCZOS)
    rgba = np.array(mini)
    mask = rgba[:,:,3] >= 108
    if mask.sum() < 117:
        # Broadening fine pen strokes by half a cell preserves readability at phone scale.
        image = image.filter(ImageFilter.MaxFilter(3))
        rgba = np.array(image.resize(size,Image.Resampling.LANCZOS))
        mask = rgba[:,:,3] >= 77
    for cc in components(mask):
        if len(cc) < 4:
            for y,x in cc: mask[y,x] = False
    if mask.sum() < 105: return None
    y,x = np.where(mask)
    return rgba[y.min():y.max()+1,x.min():x.max()+1,:3], mask[y.min():y.max()+1,x.min():x.max()+1]


def quantize(rgb, mask):
    # Choose real painted colors. A weighted farthest seed retains small eyes, handles,
    # and hems that median-cut can average away. Refine them on the occupied cells.
    samples = rgb[mask].astype(np.float64)
    quantized = ((samples // 16) * 16 + 7.5)
    keys,counts = np.unique(quantized,axis=0,return_counts=True)
    centers = [keys[counts.argmax()]]
    for _ in range(4):
        d = ((keys[:,None,:] - np.asarray(centers)[None,:,:])**2).sum(axis=2).min(axis=1)
        score = d * counts**.65
        best = score.argmax()
        if d[best] < 38**2 or score[best]<12000: break
        centers.append(keys[best])
    centers = np.array(centers)
    for _ in range(6):
        labels = ((samples[:,None,:]-centers[None,:,:])**2).sum(axis=2).argmin(axis=1)
        centers = np.array([samples[labels==i].mean(axis=0) if (labels==i).any() else c
                            for i,c in enumerate(centers)])
    cells = np.full(mask.shape,-1,int); cells[mask] = labels
    if len(centers)==1:
        # A second tone defines a lower-right edge on entirely single-ink props.
        ys,xs = np.where(mask)
        light = (ys / max(1,mask.shape[0]-1) + xs / max(1,mask.shape[1]-1)) > 1.18
        if light.any():
            cells[ys[light],xs[light]] = 1
            centers = np.vstack((centers, centers[0]*.78))
    # The in-game shader maps light/dark luminance. Avoid near-black pen outlines and
    # retina-white patches before that mapping while retaining the source hue.
    centers = np.clip(centers*.85 + [24,24,26], 28,231).astype(int)
    return cells, ['#%02X%02X%02X'%tuple(c) for c in centers]


def save_page(levels, path):
    sw,sh,columns = 128,125,10
    out = Image.new('RGB',(sw*columns,sh*math.ceil(len(levels)/columns)), '#eef1f5')
    draw = ImageDraw.Draw(out)
    try: font = ImageFont.truetype('C:/Windows/Fonts/segoeui.ttf',12)
    except OSError: font = ImageFont.load_default()
    for i,v in enumerate(levels):
        x,y = i%columns*sw,i//columns*sh
        size= min(4, int(min((sw-20)/v['width'],(sh-28)/v['height'])))
        xx=x+(sw-size*v['width'])//2; yy=y+(sh-24-size*v['height'])//2
        for r,row in enumerate(v['rows']):
            for c,ink in enumerate(row):
                if ink!='.':draw.rectangle((xx+c*size,yy+r*size,xx+c*size+size-1,yy+r*size+size-1),fill=v['palette'][int(ink)])
        draw.text((x+4,y+sh-20),str(v['level'])+' '+v['title'][:17],font=font,fill='#192b45')
    out.save(path)


def run(work,output,limit):
    items = json.loads((work/'candidates.json').read_text(encoding='utf-8'))
    # Favor specific subjects over close relatives, then distribute unrelated objects
    # through the campaign instead of grouping all vehicles, foods or tools together.
    items.sort(key=lambda v: (EARLY.index(v['slug']) if v['slug'] in EARLY else 100,
                              stable_key('ArrowSwarm-gallery-'+v['slug'])))
    levels, seen_titles, seen_masks, rejected = [],set(),set(),Counter()
    for item in items:
        if item['title'].casefold() in seen_titles: continue
        img = Image.open(work/'rasters'/(item['source']+'--'+item['slug']+'.png')).convert('RGBA')
        result = sample(img, 214 + 62*len(levels)/950)
        if result is None:
            rejected['small'] += 1; continue
        pixels,mask = result
        cells,palette = quantize(pixels,mask)
        if item['slug'] in SUBJECTS:
            cells = thicken(cells)
            mask = cells>=0
        signature = (mask.shape,np.packbits(mask).tobytes())
        if signature in seen_masks: rejected['identical silhouette']+=1;continue
        seen_masks.add(signature); seen_titles.add(item['title'].casefold())
        rows=[''.join('.' if ink<0 else str(ink) for ink in row) for row in cells]
        levels.append(dict(level=len(levels)+51,title=item['title'],width=mask.shape[1],height=mask.shape[0],
                           palette=palette,rows=rows,source=item['source']+'/'+item['slug']))
        if len(levels)==limit:break
    print(f'{len(levels)}/{limit} subjects, excluded {dict(rejected)}',flush=True)
    if len(levels)<limit:raise SystemExit(2)
    output.parent.mkdir(parents=True,exist_ok=True)
    output.write_text('{"version":1,"levels":[\n'+',\n'.join(
        json.dumps(v,ensure_ascii=False,separators=(',',':')) for v in levels)+'\n]}\n',encoding='utf-8')
    for n in range(0,len(levels),100):
        save_page(levels[n:n+100],work/f'subjects-{n+51:04}-{levels[min(n+99,len(levels)-1)]["level"]:04}.webp')

if __name__ == '__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('work',type=Path); parser.add_argument('output',type=Path)
    parser.add_argument('--limit',type=int,default=950)
    args=parser.parse_args()
    run(args.work,args.output,args.limit)
