"""Select concrete drawings and keep only one orientation, skin and color variant."""
import hashlib
import json
from pathlib import Path


# Excluded variants repeat an existing board, encode type as lettering, or lack a
# legible subject at the game's scale. The 50 introductory subjects stay intact.
OMIT = set("""
baby-chick bear bird black-cat brown-mushroom butterfly cat cat-face duck elephant fish flamingo fox
frog hedgehog honeybee jellyfish lady-beetle octopus owl parrot peacock penguin rabbit sunflower swan
unicorn tulip turtle whale rocket sailboat castle teapot blue-book notebook-with-decorative-cover
crab crown dragon polar-bear turtle spouting-whale soft-ice-cream red-apple green-book orange-book
service-dog bird blackbird guides-dog shamrock dog-face horse-face pig-face cow-face mouse-face
monkey-face tiger-face dragon-face rabbit-face nest-with-eggs leaf-fluttering-in-wind ice-cream
beer-mug bottle-with-popping-cork clinking-beer-mugs clinking-glasses cocktail-glass sake wine-glass
tumbler-glass kitchen-knife 2nd-place-medal 3rd-place-medal slot-machine mahjong-red-dragon
military-medal flower-playing-cards joker heart-suit bell-with-slash cigarette dagger crossed-swords
funeral-urn coffin headstone thong-sandal syringe pill low-battery dollar-banknote euro-banknote
pound-banknote yen-banknote chart-increasing-with-yen credit-card briefs bikini thong-sandal
military-helmet drop-of-blood water-pistol speaker-high-volume speaker-medium-volume
closed-mailbox-with-lowered-flag open-mailbox-with-raised-flag open-mailbox-with-lowered-flag
card-index-dividers camera-with-flash chart-decreasing envelope-with-arrow incoming-envelope
left-luggage locked-with-pen mobile-phone-with-arrow magnifying-glass-tilted-right
full-moon-face first-quarter-moon-face last-quarter-moon-face new-moon-face
full-moon last-quarter-moon first-quarter-moon new-moon waxing-crescent-moon waxing-gibbous-moon
waning-crescent-moon waning-gibbous-moon sun-with-face globe-showing-asia-australia
globe-showing-europe-africa sun-behind-small-cloud sun-behind-large-cloud cloud-with-lightning-and-rain
oncoming-automobile oncoming-bus oncoming-police-car oncoming-taxi love-hotel map-of-japan
airplane-arrival airplane-departure snowman-without-snow hourglass-done speedboat cityscape-at-dusk
japanese-post-office closed-book page-facing-up tear-off-calendar globe-with-meridians
chart-increasing eight-pointed-star glowing-star high-voltage military-helmet firecracker
broken-chain identification-card razor leather-belt unopened-book muted-speaker e-mail toilet
""".split())

BASE_CATEGORIES = ['Animals & Nature', 'Food & Drink', 'Activities', 'Objects', 'Travel & Places']
SPECIAL = """
artist astronaut baby-angel call-me-hand clapping-hands construction-worker cook crossed-fingers
detective ear eye eyes factory-worker farmer firefighter flexed-biceps folded-hands foot footprints
guard handshake health-worker heart-hands horse-racing judge mechanical-arm mechanical-leg
mechanic ninja nose office-worker ok-hand person-biking person-bouncing-ball person-cartwheeling
person-climbing person-elf person-fairy person-fencing person-genie person-golfing person-in-bed
person-in-lotus-position person-juggling person-kneeling person-lifting-weights person-mage
person-merpeople person-playing-handball person-playing-water-polo person-rowing-boat person-running
person-superhero person-surfing person-swimming person-taking-bath person-walking pilot police-officer
prince princess raised-hand scientist singer skier snowboarder student teacher technologist
thumbs-up tooth troll victory-hand waving-hand writing-hand
alien alien-monster clown-face cowboy-hat-face face-with-monocle ghost robot sleeping-face
speech-balloon thought-balloon sweat-droplets heart-on-fire heart-with-ribbon grinning-face
smiling-face-with-sunglasses see-no-evil-monkey left-speech-bubble party-popper
atom-symbol fleur-de-lis infinity eight-spoked-asterisk peace-symbol recycling-symbol
trident-emblem yin-yang
""".split()

# Each entry is a distinct illustrated prop, animal pose, building or activity.
# The second set fills gaps in the subjects represented by Unicode emoji.
PARK = """
arc-de-triomphe booth brdige-three bridge-one building-four chimney chinese-pavilion circle-house city-gate
clock-tower dome dubai eiffel-tower escalators fence-one garage great-wall green-house light-house
maya monument-one museum-one nuclear-plant pagoda palace pearl-of-the-orient phone-booth
pyramid security-stall shop shopping-mall signal-tower-one space-colony taj-mahal tower-of-babel tower-of-pisa
basketball-clothes belt chef-hat clothes-cardigan clothes-hoodie clothes-pants-sweat clothes-suit clothes-sweater
clothes-turtleneck clothes-windbreaker coat-hanger diamond-necklace full-dress-longuette hanfu-chinese-style
magic-hat men-jacket perfume retro-bag short-skirt slippers straw-hat sun-hat three-d-glasses
trousers-bell-bottoms vest women-coat woolen-hat airplane-window brake-pads car-battery consignment
gate-machine guide-board hot-air-balloon manual-gear map-road passport-one pennant road-cone road-sign-both
steering-wheel theater tour-bus electric-drill engineering-vehicle hammer-and-anvil industrial-scales
land-surveying led-diode oscillator petrol potentiometer resistor solar-energy-one stack-light tape-measure
wind-turbine pinwheel ripple fruiter baby-car-seat baby-mobile baby-sling bib children-pyramid crib
float onesies pacifier paper-ship rattle rocking-horse sippy-cup steoller tire-swing barber-brush barber-clippers
comb cosmetic-brush english-mustache eyebrow face-powder hair-brush hair-clip hand-cream mascara
massage-chair massage-table reel spa-candle air-bike archery baseball-bat basketball-stand checkerboard
court diving-bottle diving-suit dumbbell five-star-badge golf-course gymnastics-one rings
rope-skipping scoreboard skiing-nordic spikedshoes spinning-top swimming-pool torch towel treadmill
whistling wingsuit-flying acoustic film fm music-cd piano tape barbecue bread-machine chafing-dish
chopping-board glove hot-pot juice macadamia-nut measuring-cup oven oven-tray pumpkin radish
refrigerator scallion shovel soybean-milk-maker thermos-cup tray vegetable-basket vicia-faba
handheld air-conditioning calculator capacitor charging-treasure chip dashboard-one data-server
desk-lamp dome-light drone electric-iron electronic-pen ethernet-on hair-dryer-one hard-disk
hdmi-cable intercom kettle memory-card microwave-oven mini-sd-card phonograph power-supply
remote-control round-socket router sim-card solid-state-disk stapler stereo-one strongbox
surveillance-cameras u-disk vacuum-cleaner virtual-reality-glasses washing-machine webcam
first-aid-kit gauze hospital-bed medicine-bottle nurse-cap weight boiler coffee-machine door-handle
double-bed fan floor-tile sofa terrace bookshelf picture-album notebook-and-pen blackboard
certificate energy-socket gavel radar-three color-card cuvette flask vial compass
""".split()

TITLE = {
    "brdige-three":"Stone Viaduct", "bridge-one":"Arch Bridge", "building-four":"Stepped Tower",
    "skyline":"Skyline", "booth":"Festival Booth", "city-one":"Skyline", "maya":"Mayan Pyramid",
    "maya-pyramid":"Mayan Pyramid", "dubai":"Sail Tower", "pearl-of-the-orient":"Pearl Tower",
    "brdige":"Bridge", "arc-de-triomphe":"Triumphal Arch", "eiffel-tower":"Eiffel Tower",
    "nuclear-plant":"Cooling Towers", "museums":"Museum", "consignment":"Freight Crate",
    "gate-machine":"Ticket Gate", "oscillator":"Quartz Crystal", "petrol":"Oil Derrick",
    "solar-energy-one":"Solar Panel", "fruiter":"Fruit Tree", "children-pyramid":"Stacking Rings",
    "float":"Pool Float", "steoller":"Baby Stroller", "reel":"Film Reel", "five-star-badge":"Star Badge",
    "whistling":"Referee Whistle","acoustic":"Loudspeaker Cabinet","fm":"Radio Dial",
    "handheld":"Pocket Game Console","charging-treasure":"Power Bank","u-disk":"USB Drive",
    "electronic-pen":"Drawing Stylus","radar-three":"Radar Dish","compass":"Compass",
    "compass:park":"Drafting Compass", "round-socket":"Power Socket","guide-board":"Trail Marker",
    "glove":"Oven Mitt","float":"Pool Float","articulated-lorry":"Articulated Lorry",
    "vicia-faba":"Broad Beans","piata":"Piñata","cattle":"Dairy Cow","closed-mailbox-with-raised-flag":"Mailbox",
    "boar":"Wild Boar","globe-showing-americas":"Earth","maple-leaf":"Maple Leaf",
    "magnifying-glass-tilted-left":"Magnifying Glass","person-merpeople":"Mermaid",
    "man-with-veil":"Wedding Veil","skis":"Cross-country Skis","sport-utility-vehicle":"Off-road Vehicle",
    "house-with-garden":"Garden Cottage","running-shirt":"Athletics Jersey",
    "musical-note":"Quaver","musical-notes":"Paired Notes","t-rex":"Tyrannosaurus",
    "1st-place-medal":"Gold Medal","hamsa":"Hamsa Hand","nazar-amulet":"Blue Eye Bead",
    "box":"Storage Box","park":"Park","soybean-milk-maker":"Soy Milk Maker",
    "diving-bottle":"Scuba Tank","english-mustache":"Curled Moustache",
    "swimming-pool":"Swimming Pool","firefighter":"Firefighter","mechanical-arm":"Robot Arm",
    "mechanical-leg":"Robot Leg","office-worker":"Desk Worker","health-worker":"Doctor",
    "person-in-bed":"Sleepyhead","black-nib":"Ink Nib","flat-shoe":"Ballet Flat",
    "open-book":"Open Book","mosquito":"Mosquito","cue-ball":"Cue Ball","globe-with-meridians":"Globe",
}

PALETTES = [
    ('#78bd7b','#416a50','#d2e49e'), ('#eb916b','#aa5260','#f8d39a'),
    ('#6fa9d4','#4a648c','#a9dbe9'), ('#d69fd0','#84669e','#f4d7e1'),
    ('#dea75c','#9b6f49','#f6d59c'), ('#74b9aa','#477c82','#c7e6cf'),
]

def stable_key(key):
    return hashlib.sha256(key.encode()).hexdigest()

def item(source, group, slug):
    name = TITLE.get(slug + ':park', '') if source == 'icon-park' else ''
    if not name:
        name = TITLE.get(slug, slug.removeprefix('person-').removeprefix('clothes-')
                         .removesuffix('-one').removesuffix('-three').replace('-', ' ').title())
    ink = PALETTES[int(stable_key(slug)[:6], 16) % len(PALETTES)]
    return dict(source=source, slug=slug, group=group, title=name, ink=ink)

def collect(work):
    def pinned(name, checksum):
        raw=(work/name).read_bytes()
        if hashlib.sha256(raw).hexdigest()!=checksum:
            raise ValueError(f'{name} is not the source revision listed in ARTWORK.md')
        return json.loads(raw)
    flat = pinned('fluent-flat.json', '239729bdc88834a70b2fa978c9e39f05015a3f8e7d2d446f7bcfe4ac30047cb9')
    park = pinned('icon-park.json', '5e07048abccd5442e4b34b573c3f2818d1a0912981dd9b38410b03f22da0d32d')
    items = []
    for group,names in flat['categories'].items():
        for slug in names:
            if slug in OMIT or slug.endswith(('-thirty','-oclock')) or slug not in flat['icons']:
                continue
            if group in BASE_CATEGORIES or slug in SPECIAL:
                items.append(item('fluent-flat',group,slug))
    seen = {v['title'].casefold() for v in items}
    for group,names in park['categories'].items():
        for slug in names:
            if slug not in PARK or slug not in park['icons']: continue
            v = item('icon-park',group,slug)
            if v['title'].casefold() not in seen: items.append(v); seen.add(v['title'].casefold())
    return items

if __name__ == '__main__':
    import sys
    work = Path(sys.argv[1])
    choices = collect(work)
    (work/'candidates.json').write_text(json.dumps(choices,ensure_ascii=False),encoding='utf-8')
    print(f"{len(choices)} curated artwork candidates")
