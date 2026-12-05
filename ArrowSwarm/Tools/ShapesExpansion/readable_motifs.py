"""Original board-scale shape art for offline review of the Shapes campaign.

Drawings are composed in a 24-unit square and sampled at playing-grid resolution.
Paint layers are deliberately broad so most survive assignment to whole arrows.
"""

from dataclasses import dataclass
from math import hypot

from readable_extra_motifs import extra_motifs
from readable_more_motifs import more_motifs


@dataclass(frozen=True)
class Motif:
    title: str
    title_tr: str
    group: str
    palette: tuple
    layers: tuple
    mirror: bool = False


def poly(ink, *points):
    return "polygon", ink, points


def ellipse(ink, left, top, right, bottom):
    return "ellipse", ink, (left, top, right, bottom)


def stroke(ink, width, *points):
    return "stroke", ink, (width, points)


def box(ink, left, top, right, bottom):
    return poly(ink, (left, top), (right, top), (right, bottom), (left, bottom))


ANIMALS, FOOD, THINGS, PLACES = 'Hayvanlar', 'Yiyecekler', 'Nesneler', 'Mekânlar'
NATURE, TOYS, VEHICLES = 'Doğa', 'Oyuncaklar ve oyun', 'Araçlar'

# A transparent layer uses ink -1. Holes and notches carry the distinguishing
# shape even when the viewer cannot see the palette.
MOTIFS = {
    'crocodile': Motif('Crocodile', 'Timsah', ANIMALS, ('#429C55', '#83CC5B', '#F6CF66', '#285B4B'), (
        poly(0, (0,5),(3,7),(7,9),(12,8),(13,5),(17,5),(18,8),(24,8),(24,12),(20,12),
             (20,14),(24,14),(23,17),(17,17),(16,19),(16,22),(13,22),(12,18),(9,18),
             (9,22),(5,22),(6,17),(3,14),(1,11)),
        poly(1, (3,9),(8,11),(13,10),(16,7),(19,10),(24,9),(24,12),(17,13),(14,17),(8,16),(4,14)),
        box(2, 14, 6, 17, 9), box(3, 15, 6, 17, 8), stroke(2, 2, (20,15),(22,15)),
    ), True),
    'ferris-wheel': Motif('Ferris Wheel', 'Dönme dolap', PLACES, ('#6179CE', '#ED779D', '#54BBD6', '#E7AE40'), (
        stroke(0, 3.5, (6,22),(11.8,11),(18,22)), stroke(0, 3, (3,22),(21,22)),
        ellipse(0, 1, 0, 23, 20), ellipse(-1, 5, 3.7, 19, 16.3),
        stroke(2, 2.5, (12,4),(12,16)), stroke(2, 2.5, (5,10),(19,10)), ellipse(3, 9, 7, 15, 13),
        box(1, 9, 0, 15, 4), box(1, 0, 8, 5, 13), box(1, 19, 8, 24, 13),
        box(1, 3, 15, 8, 19), box(1, 16, 15, 21, 19),
    )),
    'cupcake': Motif('Cupcake', 'Cupcake', FOOD, ('#C46D49', '#EF7AAE', '#E44770', '#E5AC6E'), (
        poly(0, (3,13),(21,13),(19,23),(5,23)),
        poly(3, (7,15),(11,15),(11,23),(8,23)), poly(3, (14,15),(18,15),(16,23),(13,23)),
        ellipse(1, 1, 8, 23, 17), ellipse(1, 4, 5, 20, 12), ellipse(1, 8, 3, 17, 9),
        ellipse(2, 10, 0, 15, 5), stroke(2, 2.2, (3,13),(8,15),(14,13),(20,13)),
    )),
    'koala': Motif('Koala', 'Koala', ANIMALS, ('#8292AA', '#CE94AC', '#556076', '#C8D6E6'), (
        ellipse(0, 0, 2, 10, 13), ellipse(0, 14, 2, 24, 13),
        ellipse(1, 2, 4, 8, 10), ellipse(1, 16, 4, 22, 10), ellipse(0, 3, 5, 21, 22),
        ellipse(3, 6, 11, 18, 22), ellipse(2, 5, 9, 9, 13), ellipse(2, 15, 9, 19, 13), ellipse(2, 9, 9, 15, 18),
    )),
    'croissant': Motif('Croissant', 'Kruvasan', FOOD, ('#EBA54D', '#BE733B', '#F7CD6B'), (
        poly(0, (0,15),(2,7),(7,3),(17,3),(22,7),(24,15),(21,21),(17,19),(19,15),(17,13),
             (7,13),(5,15),(7,19),(3,21)),
        poly(1, (4,6),(8,4),(10,13),(7,14),(5,12)), poly(1, (17,4),(20,6),(19,12),(17,14),(14,13)),
        poly(2, (9,3),(15,3),(14,10),(10,10)), poly(2, (0,14),(4,10),(6,12),(5,15),(3,19)),
        poly(2, (24,14),(20,10),(18,12),(19,15),(21,19)),
    )),
    'grand-piano': Motif('Grand Piano', 'Kuyruklu piyano', THINGS, ('#5D5DA1', '#929ADA', '#F0D3A4', '#4A435F'), (
        poly(1, (5,10),(20,1),(23,1),(24,4),(13,10)), stroke(3, 2, (18,6),(18,11)),
        poly(0, (0,11),(8,10),(21,10),(24,13),(22,16),(0,17)),
        box(3, 3, 15, 7, 22), box(3, 17, 14, 21, 22), box(0, 0, 12, 12, 18), box(2, 0, 12, 12, 16),
        box(3, 2, 12, 4, 14), box(3, 6, 12, 8, 14), box(3, 10, 12, 12, 14),
    ), True),
    'boomerang': Motif('Striped Boomerang', 'Çizgili bumerang', TOYS, ('#CE7841', '#E8B254', '#9F573B'), (
        poly(0, (1,5),(5,5),(13,12),(15,13),(19,7),(21,3),(24,3),(24,10),(21,16),
             (17,21),(12,21),(5,16),(0,10)),
        poly(1, (4,7),(12,13),(16,16),(20,11),(21,15),(16,20),(12,20),(4,14)),
        poly(2, (1,5),(5,5),(8,8),(5,13),(1,10)), poly(2, (21,3),(24,3),(24,9),(20,9)),
    ), True),
    'hourglass': Motif('Hourglass', 'Kum saati', THINGS, ('#55A2B9', '#8DD5D7', '#E4AA4B', '#5266AA'), (
        box(3, 2, 0, 22, 3), box(3, 2, 21, 22, 24),
        poly(0, (4,3),(20,3),(18,8),(15,11),(15,13),(18,16),(20,21),(4,21),(6,16),(9,13),(9,11),(6,8)),
        poly(1, (7,4),(17,4),(15,8),(13,10),(11,10),(9,8)),
        poly(2, (7,6),(17,6),(14,10),(13,12),(11,12),(10,10)),
        poly(2, (10,16),(14,16),(18,20),(6,20)),
    )),
    'saturn': Motif('Saturn', 'Satürn', NATURE, ('#A272D7', '#704BB3', '#F5C651', '#C99038'), (
        poly(3, (0,14),(3,9),(9,6),(16,4),(22,4),(24,6),(24,10),(22,13),(18,16),(8,20),(2,20),(0,18)),
        poly(-1, (4,14),(7,11),(15,8),(21,7),(20,10),(17,12),(9,16),(4,17)),
        ellipse(0, 6, 2, 19, 21), poly(1, (7,11),(10,13),(14,13),(18,10),(18,15),(16,19),(11,20),(8,17)),
        poly(2, (0,14),(3,14),(4,16),(8,16),(17,12),(21,9),(24,6),(24,10),(22,13),(18,16),(8,20),(2,20),(0,18)),
    )),
    'ornate-key': Motif('Brass Ring Key', 'Yuvarlak başlı anahtar', THINGS, ('#E6AF43', '#BA7542', '#F2D56F'), (
        ellipse(0, 0, 1, 15, 17), ellipse(-1, 4, 5, 11, 13),
        poly(0, (12,10),(24,10),(24,19),(20,19),(20,16),(17,16),(17,21),(13,21),(13,15),(10,15)),
        stroke(2, 2.5, (1,8),(3,4),(7,2),(11,4)),
        poly(1, (0,11),(4,12),(7,14),(12,12),(24,12),(24,19),(20,19),(20,16),(17,16),(17,21),
             (13,21),(13,15),(10,16),(5,16),(2,15)),
    ), True),
    'mailbox': Motif('Flag Mailbox', 'Bayraklı posta kutusu', THINGS, ('#567FC7', '#82B6E6', '#E16A6D', '#99754C'), (
        box(3, 9, 13, 14, 24), poly(0, (1,8),(3,5),(6,4),(19,4),(23,7),(23,16),(1,16)),
        box(1, 4, 7, 18, 13), poly(0, (18,4),(21,5),(23,7),(23,16),(18,16)),
        box(2, 12, 2, 15, 12), box(2, 12, 0, 21, 5), box(3, 1, 12, 5, 15),
    ), True),
    'gift-box': Motif('Gift Box', 'Hediye kutusu', THINGS, ('#6389D1', '#9DBEEB', '#EF8585', '#CC5671'), (
        box(0, 3, 10, 21, 23), box(1, 1, 8, 23, 13), box(2, 9, 7, 15, 23), box(3, 10, 11, 14, 23),
        poly(2, (4,0),(8,0),(13,6),(13,9),(7,9),(2,6),(2,3)),
        poly(2, (20,0),(16,0),(11,6),(11,9),(17,9),(22,6),(22,3)),
        poly(-1, (5,3),(7,3),(10,6),(7,6),(5,5)), poly(-1, (19,3),(17,3),(14,6),(17,6),(19,5)),
        box(3, 10, 6, 14, 10),
    )),
    'game-controller': Motif('Game Controller', 'Oyun kumandası', TOYS, ('#6474BD', '#9CB3E7', '#EDA95F', '#D974B3'), (
        poly(0, (2,6),(5,3),(9,3),(11,5),(13,5),(15,3),(19,3),(22,6),(24,17),(23,21),
             (19,21),(15,15),(9,15),(5,21),(1,21),(0,17)),
        poly(1, (3,8),(6,5),(9,6),(11,7),(13,7),(15,6),(18,5),(21,8),(22,15),(19,16),(16,13),(8,13),(5,16),(2,15)),
        box(0, 3, 8, 10, 11), box(0, 5, 6, 8, 13), ellipse(2, 14, 7, 18, 11), ellipse(3, 18, 10, 22, 14),
    )),
    'traffic-signal': Motif('Traffic Signal', 'Trafik ışığı', PLACES, ('#64658A', '#E86D6C', '#F3B94D', '#58B87D'), (
        box(0, 5, 0, 19, 22), box(0, 10, 20, 14, 24),
        box(0, 2, 2, 22, 5), box(0, 2, 9, 22, 12), box(0, 2, 16, 22, 19),
        ellipse(1, 8, 0.8, 16, 7.2), ellipse(2, 8, 7.8, 16, 14.2), ellipse(3, 8, 14.8, 16, 21.2),
    )),
    'racing-car': Motif('Racing Car', 'Yarış arabası', VEHICLES, ('#D75374', '#6075B9', '#86C9E3', '#ED9867'), (
        box(0, 0, 7, 8, 10), box(0, 3, 9, 6, 14),
        poly(0, (0,16),(9,12),(12,8),(15,8),(17,12),(24,15),(24,19),(6,20),(0,19)),
        poly(2, (12,9),(15,9),(17,13),(10,13)), poly(3, (9,14),(16,14),(24,16),(24,19),(7,18)),
        ellipse(1, 2, 14, 11, 23), ellipse(1, 17, 15, 24, 22), ellipse(2, 4, 16, 9, 21), ellipse(2, 18.5, 16.5, 22.5, 20.5),
    ), True),
    'rhinoceros': Motif('White Rhinoceros', 'Beyaz gergedan', ANIMALS, ('#9485A9', '#6C628A', '#CFBADD', '#EBCBA1'), (
        poly(0, (0,12),(4,7),(11,5),(15,7),(16,3),(19,4),(18,8),(21,11),(24,12),(24,17),
             (19,18),(18,22),(14,22),(13,18),(8,18),(7,22),(3,22),(3,18),(0,16)),
        poly(2, (1,12),(5,8),(11,7),(15,10),(17,14),(15,17),(6,17),(2,15)),
        poly(3, (20,12),(23,7),(24,8),(24,14),(21,15)), ellipse(1, 16, 9, 20, 13),
    ), True),
    'mitten': Motif('Winter Mitten', 'Kış eldiveni', THINGS, ('#5E93D5', '#8ECBE5', '#6470B2'), (
        poly(0, (0,11),(2,9),(4,9),(7,13),(7,4),(9,1),(15,0),(19,2),(21,5),(21,16),(18,18),
             (18,23),(6,23),(6,18),(2,16)),
        poly(1, (9,5),(11,2),(15,1),(18,3),(17,9),(14,11),(10,10)), box(2, 6, 18, 18, 23),
        stroke(1, 2, (7,19),(16,19)),
    ), True),
    'roller-skate': Motif('Quad Roller Skate', 'Dört tekerli paten', THINGS, ('#D881BC', '#A46BC2', '#E5AC5E', '#85BDD9'), (
        poly(0, (2,0),(11,0),(11,7),(15,11),(21,11),(24,13),(24,17),(2,17)),
        poly(1, (2,0),(5,0),(5,12),(10,14),(24,14),(24,17),(2,17)),
        box(3, 2, 16, 23, 19), stroke(3, 2, (6,5),(11,5)), stroke(3, 2, (6,8),(11,8)),
        ellipse(2, 2, 17, 9, 24), ellipse(2, 15, 17, 22, 24),
        ellipse(1, 4, 19, 7, 22), ellipse(1, 17, 19, 20, 22),
    ), True),
    'lighthouse': Motif('Lighthouse', 'Deniz feneri', PLACES, ('#DD6E74', '#EED5A9', '#EBA94B', '#676EA0'), (
        poly(0, (5,23),(7,8),(17,8),(19,23)), box(3, 4, 21, 20, 24),
        poly(1, (6,16),(17,12),(18,16),(5.5,22)), box(2, 7, 4, 17, 9), box(3, 10, 4, 13, 9),
        poly(0, (5,4),(10,0),(14,0),(19,4)), box(3, 5, 8, 19, 11), box(3, 10, 19, 14, 23),
    )),
    'overalls': Motif('Overalls', 'Bahçıvan tulumu', THINGS, ('#5F83C6', '#89BBE0', '#E9AE5E'), (
        poly(0, (3,0),(8,0),(8,6),(16,6),(16,0),(21,0),(21,10),(22,13),(21,24),(14,24),
             (13,17),(11,17),(10,24),(3,24),(2,13),(3,10)),
        poly(1, (6,6),(18,6),(18,13),(14,16),(9,16),(6,13)),
        box(2, 4, 5, 8, 8), box(2, 16, 5, 20, 8), box(0, 9, 9, 15, 13),
    )),
    'moose': Motif('Moose', 'Geyik', ANIMALS, ('#A86B45', '#E1A45D', '#B88163', '#6F536B'), (
        poly(2, (0,2),(3,2),(4,6),(6,6),(5,2),(8,2),(9,8),(11,10),(8,14),(5,11),(1,9)),
        poly(2, (24,2),(21,2),(20,6),(18,6),(19,2),(16,2),(15,8),(13,10),(16,14),(19,11),(23,9)),
        ellipse(0, 5, 8, 19, 18), ellipse(0, 8, 12, 16, 24), ellipse(1, 7, 17, 17, 24),
        box(3, 8, 12, 11, 15), box(3, 13, 12, 16, 15), ellipse(3, 9, 19, 15, 22),
    )),
    'seahorse': Motif('Seahorse', 'Denizatı', ANIMALS, ('#D29B55', '#EDBD63', '#8971B7', '#65628A'), (
        poly(0, (3,1),(9,0),(14,1),(17,5),(23,7),(23,11),(17,12),(13,10),(12,13),(15,18),
             (14,22),(10,24),(4,24),(1,21),(1,16),(5,14),(8,16),(8,19),(5,20),(8,21),(11,19),(8,15),(7,9),(2,7)),
        poly(2, (2,7),(7,8),(10,11),(8,14),(4,12),(1,10)),
        poly(1, (2,4),(8,2),(13,3),(15,6),(21,8),(21,10),(16,9),(12,7),(8,8),(4,7)),
        ellipse(3, 9, 3, 13, 7), stroke(1, 2, (10,11),(12,16),(13,19),(11,22)),
    ), True),
    'toucan': Motif('Toucan', 'Tukan', ANIMALS, ('#5B5483', '#EFD166', '#E88354', '#C4ABDC'), (
        poly(0, (0,21),(4,14),(4,7),(7,3),(13,2),(17,5),(18,11),(15,14),(14,18),(10,22),(4,24)),
        poly(1, (12,3),(17,2),(22,5),(24,8),(24,12),(15,11),(13,8)),
        poly(2, (17,7),(24,8),(24,12),(16,11)),
        ellipse(3, 5, 5, 14, 16), ellipse(0, 9, 5, 13, 9),
        poly(3, (1,20),(4,16),(8,15),(11,16),(8,19),(4,22)),
    ), True),
    'snail': Motif('Snail', 'Salyangoz', ANIMALS, ('#D58C66', '#AB6455', '#8BB66C', '#DCAF72'), (
        poly(2, (0,17),(4,16),(8,17),(13,16),(16,12),(16,8),(19,7),(22,9),(23,12),(24,16),(23,20),(21,22),(3,22),(0,20)),
        stroke(2, 2.7, (19,9),(16,4)), stroke(2, 2.7, (20,9),(23,4)),
        ellipse(0, 1, 1, 17, 19), stroke(1, 2.6, (7,15),(12,14),(14,10),(12,5),(7,4),(4,8),(6,12),(10,11),(10,8)),
        ellipse(3, 17, 9, 21, 13),
    ), True),
    'narwhal': Motif('Narwhal', 'Boynuzlu balina', ANIMALS, ('#658BCD', '#9BCCEB', '#91A4DD', '#EBC974'), (
        poly(0, (0,4),(4,5),(6,8),(8,5),(11,4),(12,7),(9,12),(10,15),(12,15),(16,10),(20,9),(23,10),
             (24,13),(24,17),(20,20),(14,21),(8,19),(5,16),(5,12),(2,10),(0,7)),
        poly(1, (7,15),(12,17),(18,16),(24,14),(24,17),(20,20),(14,21),(8,19)),
        poly(2, (12,17),(17,17),(16,21),(13,24),(10,23)),
        poly(3, (20,10),(24,2),(24,12),(22,15)), ellipse(0, 18, 11, 22, 15),
    ), True),
    'cactus-bloom': Motif('Flowering Cactus', 'Çiçekli kaktüs', NATURE, ('#61A479', '#8FC88A', '#DD7895', '#D69A68'), (
        box(0, 9, 5, 15, 17), ellipse(0, 9, 2, 15, 9), stroke(0, 4.2, (4,7),(4,12),(11,14)),
        stroke(0, 4.2, (20,6),(20,11),(14,13)), poly(3, (4,15),(20,15),(18,24),(6,24)),
        box(3, 3, 15, 21, 18), box(1, 11, 6, 13, 15), stroke(1, 1.9, (18,7),(18,10),(15,12)),
        ellipse(2, 8, 0, 16, 5), ellipse(3, 10, 1, 14, 4),
    )),
    'four-leaf-clover': Motif('Four-leaf Clover', 'Dört yapraklı yonca', NATURE, ('#62A972', '#97CA73', '#467D66'), (
        stroke(2, 3, (13,12),(12,18),(8,22),(4,23)),
        ellipse(0, 2, 1, 12, 12), ellipse(0, 12, 1, 22, 12), ellipse(0, 2, 11, 12, 21), ellipse(0, 12, 11, 22, 21),
        ellipse(2, 9, 8, 15, 14), ellipse(1, 3, 2, 10, 8), ellipse(1, 14, 2, 21, 8),
        ellipse(1, 3, 12, 9, 18), ellipse(1, 15, 12, 21, 18),
    )),
    'campfire': Motif('Campfire', 'Kamp ateşi', NATURE, ('#E68159', '#EEAA58', '#F5CD6D', '#A37866'), (
        stroke(3, 4, (3,20),(21,24)), stroke(3, 4, (3,24),(21,20)),
        poly(0, (3,14),(5,9),(6,6),(9,11),(11,6),(12,0),(17,6),(20,5),(21,10),(23,14),(22,18),(19,21),(7,21),(4,18)),
        poly(1, (6,16),(7,12),(10,14),(13,6),(16,12),(19,10),(20,15),(18,20),(8,20)),
        poly(2, (10,18),(13,11),(16,15),(17,18),(16,21),(11,21)),
    )),
    'tractor': Motif('Tractor', 'Traktör', VEHICLES, ('#559E70', '#8ED5C2', '#5C6084', '#E9B656'), (
        poly(0, (0,10),(2,8),(9,8),(10,1),(19,1),(21,4),(21,10),(24,12),(24,18),(0,19)),
        poly(1, (12,3),(17,3),(18.5,9),(11,9)), box(2, 3, 5, 6, 10), box(3, 0, 13, 10, 16),
        ellipse(2, 1, 15, 10, 24), ellipse(2, 12, 11, 24, 24), ellipse(3, 4, 18, 7, 21), ellipse(3, 15, 14, 21, 21),
    ), True),
    'pickup-truck': Motif('Pickup Truck', 'Kamyonet', VEHICLES, ('#7494CF', '#A7D2E8', '#DA8E6C', '#675C85'), (
        poly(0, (0,8),(3,8),(3,12),(9,12),(10,5),(12,3),(18,3),(21,10),(24,12),(24,19),(0,19)),
        poly(1, (11,10),(13,6),(17,6),(19,10)), box(2, 2, 14, 23, 17),
        ellipse(3, 2, 15, 10, 23), ellipse(3, 15, 15, 23, 23), ellipse(1, 4, 17, 8, 21), ellipse(1, 17, 17, 21, 21),
    ), True),
    'helicopter': Motif('Helicopter', 'Helikopter', VEHICLES, ('#E18B5C', '#78B8D6', '#6372AD', '#E9BA73'), (
        stroke(2, 3.6, (6,2),(23,2)), box(2, 14, 2, 18, 8),
        poly(0, (0,5),(4,5),(5,10),(11,11),(13,7),(20,7),(24,11),(24,15),(20,18),(12,18),(9,15),(1,13)),
        poly(1, (14,8),(19,8),(22,10),(23,13),(16,13)),
        box(3, 9, 13, 16, 15), stroke(2, 2.3, (13,17),(12,20),(9,21),(21,21),(23,19)),
        stroke(2, 2.3, (19,16),(18,21)),
    ), True),
    'anchor': Motif('Anchor', 'Çapa', THINGS, ('#6081BE', '#8FBADB', '#BA9E7D'), (
        ellipse(0, 7, 0, 17, 10), ellipse(-1, 10, 3, 14, 7), box(0, 10, 8, 14, 21), box(2, 5, 10, 19, 13),
        poly(0, (0,12),(6,16),(5,18),(8,20),(12,21),(16,20),(19,18),(18,16),(24,12),(24,17),(20,21),
             (15,24),(9,24),(4,21),(0,17)),
        stroke(1, 2, (3,17),(7,21),(12,22),(17,21),(21,17)),
    )),
    'watering-can': Motif('Watering Can', 'Sulama kabı', THINGS, ('#65AD92', '#A7D49C', '#508387', '#E1A956'), (
        ellipse(2, 0, 4, 13, 17), ellipse(-1, 3, 7, 10, 14),
        poly(0, (5,9),(15,9),(16,13),(22,6),(24,7),(24,11),(16,20),(14,22),(7,22),(4,20)),
        poly(1, (7,10),(13,10),(14,15),(13,20),(8,20),(6,18)), box(2, 5, 8, 16, 10),
        poly(3, (20,5),(24,5),(24,10),(21,10),(19,8)),
    ), True),
    'lantern': Motif('Lantern', 'Gaz lambası', THINGS, ('#686FA8', '#E79C52', '#F4C97A', '#AC80BB'), (
        ellipse(0, 7, 0, 17, 11), ellipse(-1, 10, 3, 14, 8),
        poly(0, (5,8),(19,8),(21,14),(21,20),(23,21),(23,24),(1,24),(1,21),(3,20),(3,14)),
        poly(1, (7,10),(17,10),(18,15),(18,20),(6,20),(6,15)),
        poly(2, (8,19),(8,15),(11,11),(12,15),(15,13),(16,18),(14,20),(9,20)),
        box(3, 1, 21, 23, 23), box(0, 5, 7, 19, 10),
    )),
    'saxophone': Motif('Saxophone', 'Saksafon', THINGS, ('#CC8D4E', '#EAB559', '#F1CC76', '#8F674F'), (
        poly(0, (4,0),(10,0),(14,2),(15,5),(14,10),(12,16),(13,19),(16,19),(18,16),(18,13),
             (16,12),(16,8),(20,7),(24,8),(24,12),(22,14),(21,20),(17,24),(10,23),(7,20),(7,15),(9,10),(11,5),(9,4),(4,4)),
        poly(1, (5,1),(10,1),(13,3),(14,6),(11,15),(10,19),(13,22),(11,22),(8,20),(8,16),(11,6),(10,4),(5,4)),
        box(3, 2, 0, 7, 4), ellipse(2, 17, 7, 24, 11), stroke(2, 2, (12,8),(11,11),(10,14)),
    ), True),
    'cheese-wedge': Motif('Cheese Wedge', 'Peynir dilimi', FOOD, ('#D59144', '#E6AD45', '#F0C668', '#B97342'), (
        poly(2, (0,10),(10,1),(24,8),(24,20),(2,23),(0,20)),
        poly(1, (0,12),(23,9),(24,20),(2,23),(0,20)), poly(0, (17,10),(24,8),(24,20),(18,21)),
        ellipse(3, 6, 13, 12, 19), ellipse(3, 15, 14, 19, 18), ellipse(1, 9, 4, 14, 7),
    ), True),
    'acorn': Motif('Acorn', 'Meşe palamudu', NATURE, ('#B77F54', '#D5A66A', '#9D6557', '#765B77'), (
        stroke(3, 3, (11,5),(13,1),(17,1)),
        poly(0, (3,11),(21,11),(21,17),(18,21),(13,24),(11,24),(6,21),(3,17)),
        poly(1, (6,12),(13,12),(14,15),(12,21),(9,22),(6,19),(5,16)),
        ellipse(2, 1, 4, 23, 13), stroke(0, 2, (3,9),(8,7),(14,8),(20,10)),
    )),
    'wrench': Motif('Wrench', 'İngiliz anahtarı', THINGS, ('#7889BF', '#ADC3D6', '#576C9C'), (
        poly(0, (0,3),(4,0),(8,0),(8,3),(5,7),(7,10),(11,10),(14,6),(17,6),(17,10),
             (13,15),(11,16),(21,16),(24,19),(24,22),(21,24),(10,24),(6,21),(6,15),(2,13),(0,9)),
        poly(1, (1,3),(4,1),(6,1),(6,3),(3,6),(3,10),(6,12),(11,12),(13,10),(16,7),(16,10),(12,14),(6,15),(2,12)),
        stroke(2, 3, (8,19),(18,19),(22,21)),
    ), True),
    'film-camera': Motif('Film Camera', 'Film kamerası', THINGS, ('#789ACD', '#5671AC', '#B6B5DA', '#DB9C76'), (
        ellipse(1, 0, 1, 12, 13), ellipse(1, 11, 0, 24, 13), ellipse(-1, 4, 4, 8, 8), ellipse(-1, 15, 4, 20, 9),
        box(0, 1, 10, 17, 22), poly(2, (15,13),(24,9),(24,23),(15,19)),
        box(1, 2, 19, 16, 22), box(2, 4, 12, 14, 16), ellipse(3, 6, 13, 10, 17),
    ), True),
    'scissors': Motif('Scissors', 'Makas', THINGS, ('#CF759E', '#769BC5', '#A7CADF', '#795D93'), (
        poly(1, (8,13),(19,0),(22,0),(21,6),(12,16),(8,18)),
        poly(2, (12,12),(24,5),(24,8),(18,14),(10,17),(7,17)),
        ellipse(0, 0, 12, 12, 24), ellipse(-1, 3, 15, 8, 20), ellipse(0, 10, 12, 22, 24),
        ellipse(-1, 14, 15, 19, 20), ellipse(3, 9, 12, 13, 16),
    ), True),
    'telescope': Motif('Telescope', 'Teleskop', THINGS, ('#77A9CE', '#6C72B3', '#B5D3E6', '#DFAA72'), (
        stroke(1, 3.3, (12,13),(12,18),(4,24)), stroke(1, 3.3, (12,17),(20,24)),
        poly(0, (0,11),(15,3),(21,2),(24,8),(19,12),(4,17)),
        poly(2, (4,11),(17,4),(19,7),(18,9),(5,15)),
        poly(1, (16,3),(21,1),(24,7),(24,10),(20,12)), poly(3, (0,10),(5,8),(9,15),(4,18),(1,16)),
    ), True),
    'dress': Motif('Party Dress', 'Elbise', THINGS, ('#D67FA8', '#A268B4', '#EFABC2'), (
        poly(0, (4,0),(8,0),(10,5),(14,5),(16,0),(20,0),(20,8),(16,10),(16,12),(20,16),(24,23),
             (19,24),(5,24),(0,23),(4,16),(8,12),(8,10),(4,8)),
        poly(2, (6,5),(10,7),(14,7),(18,5),(17,9),(15,11),(9,11),(7,9)),
        box(1, 7, 10, 17, 14), poly(2, (9,15),(12,14),(11,23),(5,22)), poly(1, (15,14),(18,16),(22,22),(16,23)),
    )),
    'alarm-clock': Motif('Alarm Clock', 'Çalar saat', THINGS, ('#779CCC', '#AAD2E6', '#D9A17A', '#656C99'), (
        stroke(3, 3, (6,17),(4,23)), stroke(3, 3, (18,17),(20,23)),
        poly(2, (1,4),(4,0),(8,0),(10,3),(7,7),(2,8)), poly(2, (23,4),(20,0),(16,0),(14,3),(17,7),(22,8)),
        ellipse(0, 2, 4, 22, 21), ellipse(1, 5, 7, 19, 18),
        stroke(3, 2.5, (12,8),(12,13),(16,15)),
    )),
    'beehive': Motif('Bee and Hive', 'Arı ve kovanı', NATURE, ('#D49545', '#F6CB60', '#785047', '#80B9DF'), (
        stroke(2, 3, (4,1),(13,1)), stroke(0, 3.2, (9,2),(9,7)),
        poly(0, (5,7),(8,5),(12,5),(15,7),(15,10),(17,12),(17,16),(19,18),(19,22),(16,24),(3,24),
             (0,22),(0,18),(2,16),(2,12),(5,10)),
        box(1, 6, 7, 14, 10), box(1, 4, 12, 16, 15), box(1, 2, 18, 17, 21),
        ellipse(2, 6, 17, 13, 24), ellipse(3, 16, 2, 21, 7), ellipse(3, 20, 1, 24, 6),
        ellipse(1, 16, 5, 24, 11), box(2, 19, 5, 21, 10),
    )),
    'gumball-machine': Motif('Gumball Machine', 'Sakız makinesi', TOYS, ('#D97185', '#87BBD8', '#EAB75B', '#9B74BA'), (
        ellipse(1, 2, 0, 22, 17), poly(0, (7,14),(17,14),(19,21),(22,22),(22,24),(2,24),(2,22),(5,21)),
        box(0, 8, 0, 16, 3), ellipse(2, 4, 6, 10, 12), ellipse(3, 9, 8, 16, 15), ellipse(0, 14, 5, 20, 11),
        box(0, 7, 14, 17, 18), box(3, 8, 18, 16, 23), box(2, 10, 18, 14, 20),
    )),
}

REPLACEMENTS = {
    52: 'crocodile', 53: 'ferris-wheel', 54: 'cupcake', 56: 'koala',
    58: 'croissant', 59: 'grand-piano', 61: 'boomerang', 62: 'beehive', 63: 'saturn',
    64: 'ornate-key', 65: 'mailbox', 66: 'gift-box', 68: 'game-controller', 69: 'gumball-machine',
    70: 'racing-car', 71: 'rhinoceros', 73: 'mitten', 74: 'roller-skate', 75: 'lighthouse',
    77: 'overalls', 78: 'moose',
}

MOTIFS.update(extra_motifs(Motif, poly, ellipse, stroke, box))
MOTIFS.update(more_motifs(Motif, poly, ellipse, stroke, box))
MOTIF_KEYS = tuple(MOTIFS)

DENSE_MOTIFS = frozenset({
    'acorn', 'alarm-clock', 'beehive', 'campfire', 'cheese-wedge', 'dress', 'ferris-wheel',
    'film-camera', 'four-leaf-clover', 'gift-box', 'gumball-machine', 'koala', 'lantern',
    'mitten', 'overalls', 'roller-skate', 'snail', 'tractor', 'traffic-signal',
})
COMPACT_MOTIFS = frozenset({'beehive', 'film-camera', 'snail', 'tractor'})


def _inside_polygon(x, y, points):
    inside = False
    previous = points[-1]
    for current in points:
        ax, ay = previous
        bx, by = current
        if (ay > y) != (by > y) and x < ax + (bx - ax) * (y - ay) / (by - ay):
            inside = not inside
        previous = current
    return inside


def _near_stroke(x, y, width, points):
    for (ax, ay), (bx, by) in zip(points, points[1:]):
        dx, dy = bx - ax, by - ay
        fraction = max(0.0, min(1.0, ((x - ax) * dx + (y - ay) * dy) / (dx * dx + dy * dy)))
        if hypot(x - ax - fraction * dx, y - ay - fraction * dy) < width * 0.5:
            return True
    return False


def _covers(shape, x, y, parameters):
    if shape == 'polygon':
        return _inside_polygon(x, y, parameters)
    if shape == 'stroke':
        return _near_stroke(x, y, *parameters)
    left, top, right, bottom = parameters
    return ((2 * x - left - right) / (right - left)) ** 2 + ((2 * y - top - bottom) / (bottom - top)) ** 2 <= 1


def _components(cells):
    remaining = set(cells)
    while remaining:
        seed = remaining.pop()
        component, queue = [seed], [seed]
        while queue:
            x, y = queue.pop()
            for neighbor in ((x-1, y), (x+1, y), (x, y-1), (x, y+1)):
                if neighbor in remaining:
                    remaining.remove(neighbor)
                    component.append(neighbor)
                    queue.append(neighbor)
        yield component


def make_motif(key, variant=0):
    """Make a colored, tightly cropped mask used by the offline board authoring tool."""
    motif = MOTIFS[key]
    dimensions = ((22, 22), (24, 22), (22, 24), (23, 23), (24, 23), (23, 24),
                  (21, 23), (23, 21), (24, 24), (22, 23), (23, 22), (21, 24), (24, 21))
    width, height = dimensions[variant % len(dimensions)]
    inset = 3 if key in COMPACT_MOTIFS else 2 if key in DENSE_MOTIFS else 0
    width -= inset
    height -= inset
    flipped = motif.mirror and variant // len(dimensions) % 2
    cells = {}
    for row in range(height):
        y = (row + 0.5) * 24 / height
        for col in range(width):
            x = (col + 0.5) * 24 / width
            if flipped:
                x = 24 - x
            for shape, ink, parameters in reversed(motif.layers):
                if _covers(shape, x, y, parameters):
                    if ink >= 0:
                        cells[col, row] = str(ink)
                    break
    for component in _components(cells):
        if len(component) < 4:
            for position in component:
                del cells[position]
    xs, ys = zip(*cells)
    left, right, top, bottom = min(xs), max(xs), min(ys), max(ys)
    rows = [''.join(cells.get((x, y), '.') for x in range(left, right + 1))
            for y in range(top, bottom + 1)]
    return dict(title=motif.title, title_tr=motif.title_tr, group=motif.group,
                slug=key, source='authored-shapes/' + key, palette=list(motif.palette),
                width=len(rows[0]), height=len(rows), rows=rows)
