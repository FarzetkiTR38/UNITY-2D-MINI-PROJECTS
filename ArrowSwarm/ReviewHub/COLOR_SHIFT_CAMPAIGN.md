# Renk Değişimi · 1.000 bölüm

- [x] Eski kampanyayı `45940f02` commitinde yedekle.
- [x] 2, 3 ve 4 renkli çerçeveyi iki yönde döndür. Mantıksal duvar, hareketli boya ve çözüm aynı eşleşmeyi kullanıyor. İpucu gerektiğinde belirli yönü söylüyor. Ok ve duvar simgeleri renk eşleşmesini ikinci bir yoldan gösteriyor. [Xbox erişilebilirlik rehberi](https://learn.microsoft.com/en-us/gaming/accessibility/xbox-accessibility-guidelines/103)
- [x] İlk 50 bulmacayı mevcut sıra ve Unity varlık kimlikleri içinde yeniden tasarla. 950 ek bölüm 214.635 baytlık veride. İlk 100 bölümde ortalama 1,91, son 50 bölümde ortalama 8 dönüş gerekiyor. Üçüncü renk 101. bölümde, dördüncü renk 351. bölümde başlıyor.
- [x] Unity kataloğundaki 1.000 ayrı geometriyi çöz ve 31.387 atışı bağımsız yol denetimiyle tekrar yürüt. Bir dönüş bütçesi içinde yalnızca sola dönmenin kazandırdığı senaryo geçti.
- [x] Gerçek ColorShiftScene'de 1.000 bölümü normal dokunuşlarla, üç canla ve roket kullanmadan tamamla. Her dönüşten sonra görsel duvar rengini, simgeyi ve mantıksal yönü eşleştir. İki temada 2.000 Unity ekran görüntüsü ve 40 atlas kaydedildi.
- [x] Üç modda dokunma ve yakın komşu seçimi geçti. 351. bölümün sol dönüş ipucu Türkçe ve İngilizce gösterildi ve tek kaydırma yalnız bir dönüş hakkı tüketti.
- [x] 50'yi bitirmiş kayıt 150 yıldızıyla 51'i açıyor. Gerçek seçim kartı 1000'i normal oynanışta açtı. Son bölümün İleri düğmesi bölüm listesine döndü. 1080 × 1920 ve 1080 × 2400'de 240 bölüm, tema ve dil yerleşimi geçti.
- [x] 360 ve 1280 piksel genişliğinde galeri, bölüm araması, renk filtresi, açık/koyu tema, sayfalama ve inceleme işareti doğrulandı.

İçerik yeniden üretilecekse Unity Edit Mode'da **Arrow Swarm → Puzzles → Build 1000 Color Shift Levels** çalıştır. Sonraki doğrulama `ColorShiftCampaignAuthoring.Verify()`. Oyun kayıtları `Captures/ColorShift1000` altında.

Mekanik ve görünüm `d3355efe`, bölüm kataloğu `d891e0cc` commitinde.

Yerel galeriye yeni çekim eklemek için 1080 × 1920 Game View ile yalıtılmış önizlemede `ColorShiftUnityReview.Begin()` çalıştır. Ardından `Tools/ColorShiftExpansion/review_gallery.py` ile galeriyi ve aramayı yeniden üret. Sonraki incelemede galeride işaretlenen bölüm numarasını aynı temanın Unity kaydıyla karşılaştır.

[1.000 bölümün Unity galerisi](http://127.0.0.1:8200/#%2Fcaptures%2FColorShift1000%2Findex.html)

## Uzun ok yolları ve canlı renkler

- [x] Revizyon öncesi sürümü `27716131` ile sakla. İlk 50 bölümün varlık kimlikleri ve kataloğun 1.000 bölüm sırası aynı kaldı.
- [x] Okları kare parçalar yerine hücre hücre çiz. Aday seçimi uzun okları ve ardışık dar zikzakların az olduğu yerleşimleri tercih ediyor. Ortalama yol 7,58 hücreden 13,51'e çıktı. En çok dört hücreli okların oranı %49,8'den %18,7'ye indi.
- [x] 12 palet, koyu temada daha düşük renk açma eşiği ve palet içindeki renklerin dengeli dağılımı. 101 ve 351. bölümlerdeki renk geçişleri korundu. İlk 100 bölüm ortalama 1,91, son 50 bölüm ortalama 7,44 dönüş gerektiriyor.
- [x] Yalıtılmış Unity 6.3 Editor kopyasında 1.000 bölümü üret, kaydedilmiş katalogdan çöz ve 18.753 atışı bağımsız yol denetimiyle tekrar yürüt. Geometri, palet, dosya ve tarayıcı karşılaştırmaları geçti.
- [x] **Arrow Swarm → Puzzles → Review 1000 Color Shift Levels** ile gerçek Game View turunu tamamla. 1.000 bölümün tamamı üç canla ve roket kullanmadan bitti. 2.000 yeni açık/koyu çekim `Captures/ColorShiftFlow/screens` dizininde. Unity başlangıçtaki Edit Mode'a döndü.
- [x] Aynı galeride gerçek çekimleri varsayılan yap. Önceki ve yeni sürümün her bölümdeki açık/koyu çekimleri yan yana. Bölüm planı ayrı görünümde duruyor. Her dosyanın boyutu, teması ve bölüm kaydı kontrol edildi. Masaüstü ve 360 piksel genişliğindeki tarayıcıda bölüm 1, 101, 351, 999, 1.000 ve filtreler doğrulandı.

Revizyon ölçümleri `Captures/ColorShiftFlow/catalog.csv` ve `layout-metrics.json` dosyalarında. Unity turunun sonucu `runtime-verification.txt` içinde. [Önce/sonra galerisini aç](http://127.0.0.1:8200/#%2Fcaptures%2FColorShiftFlow%2Findex.html)

Sonraki görsel incelemede 101. ve 351. bölümlerin iki temasını karşılaştır. Yeniden çekimden sonra galeriye oyun içi görüntüleri eklemek için `review_layouts.py` komutuna `--unity-before Captures/ColorShift1000` ver.
