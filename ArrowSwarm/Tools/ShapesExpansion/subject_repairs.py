"""Small silhouette adjustments for subjects with very thin walking paths."""
import numpy as np


SUBJECTS = {'gate-machine','floor-tile','footprints','satellite','comb','magic-wand',
            'paperclip','bicycle','shower'}


def thicken(cells):
    # Grow artwork from its existing pigment. The biased half-cell brush closes
    # diagonal cracks without thickening both sides of a narrow interior gap.
    h,w=cells.shape
    old=np.pad(cells,1,constant_values=-1)
    out=cells.copy()
    steps=[(0,-1),(1,0),(-1,0),(0,1)]
    for y in range(h):
        for x in range(w):
            if out[y,x]>=0: continue
            near=[old[y+1+dy,x+1+dx] for dy,dx in steps]
            hits=[p for p in near if p>=0]
            if hits and (len(hits)>=2 or near[0]>=0):
                out[y,x]=max(hits,key=hits.count)
    return out
