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
