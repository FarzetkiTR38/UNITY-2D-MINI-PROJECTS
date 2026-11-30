"""Editorial triage of the Shapes campaign's Unity boards and local source artwork."""

USER_FLAGGED = frozenset({
    52, 53, 54, 56, 58, 59, 61, 62, 63, 64, 65, 66, 68, 69, 70, 71, 73, 74, 75, 77, 78,
})

USER_APPROVED = frozenset({51, 55, 60, 67, 83, 85, 92, 100})

# The first 50 boards and the reference examples anchor the comparison. These
# later subjects also retained their distinctive cues in the original Unity captures.
CLEAR_ANCHORS = USER_APPROVED | frozenset(range(1, 51)) | frozenset({
    159, 187, 214, 227, 279, 289, 315, 318, 325, 383, 405, 409, 412, 432,
    459, 498, 505, 507, 539, 615, 630, 688, 709, 738, 769, 774, 785, 802,
    819, 829, 833, 842, 854, 858, 861, 863, 867, 894, 901, 908, 930, 966, 987,
})

FOCUS_NOTES = {
    52: 'Uzun burun çeneden ayrılmıyor. Göz ve diş sırası kaybolunca timsah, dinozora benziyor.',
    53: 'Kesintili çember ve çok sayıdaki küçük boşluk tekerlek fikrini dağıtıyor.',
    54: 'Üst kısım ağaç gibi sivriliyor. Kek kabı kremayla hemen hemen aynı genişlikte.',
    56: 'Gri yüzün içinde gözler ve kulakların içi kayboluyor. Yalnızca burun belirgin kalıyor.',
    58: 'Hamur katları birbirine yakın renklerde. Tek başına C biçimi kruvasanı anlatmıyor.',
    59: 'Tuşlar ve körük kıvrımları görünmüyor. Üç renkli bölge akordiyonu tanıtmaya yetmiyor.',
    61: 'Hareket izi diskin kendisinden daha baskın. Şekil dalgaya benziyor.',
    62: 'Gri oklar yüzün göz, burun ve çene düzlemlerini birbirine karıştırıyor.',
    63: 'Kıtaların sınırı parçalanıyor. Mavi dairenin içine serpilmiş yeşil oklar kalıyor.',
    64: 'Gövde düz bir blok. Küçük kopça ve sap, el çantasını tanımlamıyor.',
    65: 'Sıkı dikdörtgenin hangi kutu olduğu ilk bakışta belli olmuyor.',
    66: 'İnce sap, poşetten ayrı bir ok gibi duruyor. İki gövde üst üste biniyor.',
    68: 'Sürücü, geniş delikli bir çerçeveye benziyor. Türünü gösteren parça seçilmiyor.',
    69: 'Yatay gövdede üç lamba fazla sıkışıyor. Renk kümelerinin çevresi yuvarlak okunmuyor.',
    70: 'Basık profilde iki tekerlek ve kabin ayrımı siliniyor.',
    71: 'Gri gövdede baş, omuz ve uzun ön kol yeterince ayrışmıyor.',
    73: 'Başparmak ve serçe parmak, avuçtan belirgin biçimde ayrılmıyor.',
    74: 'Kurdele ile beden arasında net bir bağ yok. Tek hücreli uzuvlar kesik görünüyor.',
    75: 'Eğik cephede ince katlar ve kemerler kayboluyor. Sadece boşluklu bir kule kalıyor.',
    77: 'İnce konturlu pantolon boşluklara ayrılıyor. Bel ve iki paça ilk bakışta birleşmiyor.',
    78: 'Boynuzlar görünse de kafa profili kayboluyor. Alttaki kütlenin hayvan olduğu anlaşılmıyor.',
}

# All 19 native light atlases and ten mask sheets were reviewed. These IDs are
# the first pass for changes, grouped by their most obvious visual weakness.
TRIAGE_GROUPS = {
    'Dikdörtgene dönüşen eşya': frozenset({
        81, 86, 88, 91, 111, 125, 132, 142, 148, 172, 207, 211, 235, 252, 257, 263, 269, 273,
        300, 312, 319, 323, 370, 388, 406, 415, 417, 418, 424, 428, 446, 455,
        465, 480, 509, 514, 515, 529, 557, 563, 570, 596, 604, 608, 623, 629,
        674, 685, 687, 703, 714, 727, 729, 734, 743, 749, 752, 755, 780, 786,
        797, 803, 810, 811, 839, 847, 853, 857, 866, 876, 890, 903, 910, 921,
        942, 950, 956, 959, 962, 967, 980,
    }),
    'Kaybolan dış hat veya ayırt edici parça': frozenset({
        79, 82, 84, 89, 93, 97, 98, 99, 102, 106, 109, 127, 136, 140, 146, 149, 150, 155, 176, 184, 188, 196,
        203, 205, 219, 243, 244, 246, 253, 255, 287, 292, 302, 307, 311, 320,
        321, 352, 356, 359, 374, 376, 379, 382, 385, 390, 393, 397, 414, 416,
        421, 451, 453, 454, 461, 466, 472, 476, 482, 486, 494, 496, 501, 503,
        513, 518, 525, 526, 528, 531, 547, 554, 561, 562, 564, 565, 578, 584,
        586, 587, 599, 609, 612, 616, 619, 625, 635, 641, 650, 658, 660, 668,
        678, 679, 681, 689, 690, 697, 710, 712, 713, 731, 741, 745, 754, 757,
        763, 765, 771, 778, 787, 790, 791, 795, 808, 812, 813, 823, 827, 837,
        840, 864, 865, 870, 873, 881, 884, 887, 889, 895, 898, 902, 904, 912,
        913, 915, 918, 922, 926, 928, 932, 936, 937, 938, 939, 940, 943, 945,
        953, 954, 961, 963, 965, 968, 971, 972, 974, 975, 976, 977, 982, 983,
        985, 991, 992, 998, 999,
    }),
}

HIGH_CONFIDENCE = USER_FLAGGED.union(*TRIAGE_GROUPS.values()) - CLEAR_ANCHORS
BOXES = TRIAGE_GROUPS['Dikdörtgene dönüşen eşya']
CONTOURS = TRIAGE_GROUPS['Kaybolan dış hat veya ayırt edici parça']
ANCHORS = CLEAR_ANCHORS

# Unused artwork IDs from the pinned local Fluent and IconPark source sets.
# These are a candidate pool. Choose one distinct prop per slot and confirm that
# its main cues survive rasterization, arrow packing, and both theme palettes.
ALTERNATIVES = (
    ('fluent-flat/cookie', 'Damla çikolatalı kurabiye'),
    ('fluent-flat/coconut', 'Hindistan cevizi'),
    ('fluent-flat/gear', 'Dişli çark'),
    ('fluent-flat/graduation-cap', 'Mezuniyet kepi'),
    ('fluent-flat/pirate-flag', 'Korsan bayrağı'),
    ('fluent-flat/soccer-ball', 'Futbol topu'),
    ('fluent-flat/basketball', 'Basketbol topu'),
    ('fluent-flat/baseball', 'Beyzbol topu'),
    ('fluent-flat/volleyball', 'Voleybol topu'),
    ('fluent-flat/high-heeled-shoe', 'Topuklu ayakkabı'),
    ('fluent-flat/stopwatch', 'Kronometre'),
    ('fluent-flat/nest-with-eggs', 'Yumurtalı kuş yuvası'),
    ('fluent-flat/wastebasket', 'Çöp sepeti'),
    ('fluent-flat/window', 'Pencere'),
    ('fluent-flat/framed-picture', 'Çerçeveli tablo'),
    ('fluent-flat/bottle-with-popping-cork', 'Mantarı fırlayan şişe'),
    ('fluent-flat/cocktail-glass', 'Kokteyl kadehi'),
    ('fluent-flat/beer-mug', 'Köpüklü kupa'),
    ('fluent-flat/coin', 'Madeni para'),
    ('fluent-flat/bone', 'Kemik'),
    ('fluent-flat/brain', 'Beyin'),
    ('fluent-flat/lungs', 'Akciğer'),
    ('fluent-flat/anatomical-heart', 'Anatomik kalp'),
    ('fluent-flat/skull', 'Kafatası'),
    ('fluent-flat/bomb', 'Fitilli bomba'),
    ('fluent-flat/broken-chain', 'Kopmuş zincir'),
    ('fluent-flat/nazar-amulet', 'Nazar boncuğu'),
    ('fluent-flat/atom-symbol', 'Atom modeli'),
    ('fluent-flat/shooting-star', 'Kayan yıldız'),
    ('fluent-flat/syringe', 'Şırınga'),
    ('fluent-flat/pill', 'Kapsül'),
    ('fluent-flat/x-ray', 'Röntgen filmi'),
    ('fluent-flat/toilet', 'Klozet'),
    ('fluent-flat/blackbird', 'Karakuş'),
    ('fluent-flat/chequered-flag', 'Damalı yarış bayrağı'),
    ('fluent-flat/railway-track', 'Tren rayı'),
    ('fluent-flat/sunrise-over-mountains', 'Dağların ardında gün doğumu'),
    ('fluent-flat/heart-with-arrow', 'Ok saplanmış kalp'),
    ('fluent-flat/fireworks', 'Havai fişek'),
    ('icon-park/airpods', 'Kablosuz kulaklıklar'),
    ('icon-park/coconut-tree', 'Hindistan cevizi palmiyesi'),
    ('icon-park/nail-polish', 'Oje şişesi'),
    ('icon-park/painted-eggshell', 'Boyalı yumurta'),
    ('icon-park/poker', 'İskambil kartları'),
    ('icon-park/kitchen-knife', 'Mutfak bıçağı'),
    ('icon-park/afro-pick', 'Geniş dişli tarak'),
    ('icon-park/cooking-pot', 'Kulplu tencere'),
    ('icon-park/cola', 'Pipetli kola'),
    ('icon-park/chess', 'Satranç kalesi'),
    ('icon-park/handwashing', 'El ve su damlası'),
    ('icon-park/sofa-two', 'Kollu koltuk'),
    ('icon-park/wheelchair', 'Tekerlekli sandalye'),
    ('icon-park/road-one', 'Kıvrımlı yol'),
    ('icon-park/spanner', 'Açık ağız anahtar'),
    ('icon-park/pigeon', 'Güvercin'),
    ('icon-park/frigate', 'Geminin pruvası'),
)
