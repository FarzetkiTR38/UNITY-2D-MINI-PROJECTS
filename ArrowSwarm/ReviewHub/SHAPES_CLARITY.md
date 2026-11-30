# Şekiller oynanış revizyonu

- [x] Başlangıç durumunu Unity'de kaydet. İlk bölüm 28 × 22 hücre ve 38 ok. Önceki katalogda 50 bölüm ve toplam 2.006 ok bulunuyor.
- [x] İlk kalbi 15 × 12 hücre ve 20 okla yeniden çiz. 50 bölüm artık 19–36 ok içeriyor. Toplam ok sayısı 1.381. Mevcut bölüm sırası ve 50 varlığın GUID'leri korundu.
- [x] Savunma'nın ok başı ve yuvarlatılmış çizgisiyle tüm 1.381 oku normal ve ipucu görünümünde kontrol et. Unity geometri denetiminde 37.563 kontrol geçti.
- [x] Gerçek dokunma girişinde kapalı oka ilk dokunuşun bir can götürdüğünü, tekrarda canın korunduğunu ve yol açıldığında aynı noktadan okun çıkabildiğini doğrula. Komşu ok, orta nokta ve roket seçimi de geçti. Son canı götüren farklı bir engelli ok geri dönünce kaybetme ekranı açıldı.
- [x] 50 bölümün tamamını üç canla, normal oklarla Unity'de bitir. 1080 × 1920'de açık ve koyu temada 100 başlangıç görüntüsü alınarak saha ile her iki HUD arasında en az 28,8 piksel boşluk ölçüldü.
- [x] 1080 × 2400'de açık kalbi ve koyu tavus kuşunu kontrol et. Silüet için mevcut kart kullanıldı. Kalbin 20, 10 ve 0 okunda ölçülen alfa değerleri 0,24, 0,12 ve 0 oldu. Koyu temada başlangıç değeri 0,14.
- [x] Galerinin 50 bölüm seçeneğini ve 154 görsel adresini yerel inceleme merkezinden doğrula. Testten sonra Unity tekrar MapTestScene'e döndü.

**Unity kayıtları** `Captures/ShapesClarity` altında. Katalog sonucu `catalog.json`, oynanış sonucu `runtime-verification.txt`, ölçümler `level-metrics.csv`, dokunma sonuçları `touches.txt`. Son can testi `Captures/QualityPass4/shapes-clarity-bounce.txt` içinde.

**İnceleme** Galeride ilk bölümün eski ve yeni görüntüsü yan yana. Sonraki adım kullanıcının kalbi ve diğer silüetleri incelemesi.

[Önce/sonra galerisi](http://127.0.0.1:8200/#%2Fcaptures%2FShapesClarity%2Findex.html)

## 30–40 oklu bölümler

- [x] Onaylı 19–36 oklu sürümü `40297eb7` commitinde yedekle. 50 bölümün başlangıç verileri `Captures/ShapesDetail/baseline.json` dosyasında.
- [x] 50 bölümün her birinde ok sayısını artır. Toplam 1.381'den 1.816'ya çıktı. Bölüm başına 30–40 ok düşüyor. Katalog sırası ve bölüm kimlikleri korundu. Bölümler `9a206365` commitinde.
- [x] Kalbi 15 × 12 hücre ve 20 oktan 21 × 18 hücre ve 30 oka taşı. Penguenin gagası ve kanatları, kelebeğin beli, çaydanlığın sap boşluğu ve yel değirmeninin kanatları yeniden çizildi.
- [x] Şeklin altındaki renkleri okların paletinden al. Uzun telefonda 50 bölümün iki temasında da boyalı hücreleri ve saydam kenarları kontrol et. Kalpte 30, 15 ve 0 ok kalırken açık tema opaklığı sırasıyla 0,24, 0,12 ve 0 ölçüldü.
- [x] Unity oyun döngüsünde 50 bölümün tamamını 1.816 normal okla, üç canla ve roket kullanmadan bitir. Ok ve ipucu geometrisinde 49.308 kontrol geçti. Gerçek dokunma girişinde komşu ok seçimi, tekrar dokunmada canın korunması ve yolu açılan okun yeniden seçilmesi doğrulandı.
- [x] 1080 × 1920'de her bölümün açık ve koyu tema görüntüsünü al. Oyun sahası ile HUD arasındaki en küçük boşluk 28,8 piksel. 1080 × 2400'de aynı 100 yerleşimde en küçük boşluk 184,7 piksel.
- [x] Son can testinde isabet, dönüş ve kayıp ekranını üç modda kontrol et. İlk ölçümde editör kısa dönüş animasyonunun ara karelerini kaçırdı. 1/120 saniyelik adımla tekrarda üç modda da ok yuvasına döndükten sonra kayıp ekranı açıldı. Ayrıntılar `Captures/QualityPass4/shapes-detail-bounce-sampled.txt` içinde.
- [x] 50 bölüm için karşılaştırmalı galeriyi yayınla. Masaüstü ve 360 piksel mobil görünümünde bölüm ve tema seçimi, orijinal ekran görüntüleri ve 500 görsel bağlantısı doğrulandı.

**İnceleme kayıtları** `Captures/ShapesDetail` altında. Bölüm bazında ölçümler `level-metrics.csv`, oynanış sonuçları `runtime-verification.txt`, giriş sonuçları `touches.txt` ve uzun telefon ölçümleri `tall-phones.txt` içinde.

**Sonraki adım** Galeride önce kalbin çentiğini, sonra penguen ve çaydanlıktaki renk ve boşluk ayrımını önceki sürümle karşılaştır. Bir bölüm için yeni rötuş istenirse bölüm numarası ve aynı temadaki eski/yeni Unity çekimleri üzerinden ilerle.

[50 bölümün açık/koyu karşılaştırması](http://127.0.0.1:8200/#%2Fcaptures%2FShapesDetail%2Findex.html)

## 1.000 bölümlük Şekiller kampanyası

- [x] İlk 50 bölümü ve önceki galeriyi koru. Genişlemeden önceki dal ucu `48b28b47`. Katalog, ek bölümleri sıra numarasıyla açar. Oyuncu ilerlemesi için 50 → 51 geçişi, 1.000 sınırı ve mevcut yıldızlar Unity'de kontrol edildi.
- [x] 950 yeni şekli oluştur. Tam silüet kaplaması, benzersiz geometri, dört çıkış yönü ve çözüm bağımsız araçlarla doğrulandı. Her yeni bölüm 30–40 ok içeriyor. İlk 100 yeni bölümden son 50 bölüme başlangıçta açık ok oranı %40,3'ten %23,0'a düştü. Ortalama çözüm katmanı 5,46'dan 12,66'ya çıktı. Oyun paketi 291.465 bayt. Kaynak çizim atıfları dağıtımda yer alıyor. İçerik commit'i `de40cd24`.
- [x] Unity MCP'de 1.000 bölümü 37.024 normal okla, üç canla ve roket kullanmadan bitir. Açık ve koyu temada 2.000 gerçek ekran görüntüsü ve 40 atlas üretildi. Her bölümün ekrandaki alanı ve iki temanın doğru işlenmesi kontrol edildi.
- [x] Dört haneli bölüm sayısının HUD yıldızlarına ve bölüm kartına sığdığını doğrula. 1080 × 1920 ve 1080 × 2400'de 360 bölüm/tema/dil yerleşimi geçti. Menüde 981–1000 aralığı ve 1000 kartından normal oyuna giriş kontrol edildi. Son bölüm tamamlanınca İleri oyunun bölüm listesine döndü. Yerleşim commit'i `59b1ee2a`.
- [x] Galeriyi 1.000 bölümle yayınla. 4.041 yerel adres, masaüstü ve telefon genişliğinde arama, tema, bölüm seçimi ve inceleme işaretleri doğrulandı.

**Unity kayıtları** `Captures/Shapes1000` dizininde. `catalog.json` tüm bölüm verisini ve çözüm ölçülerini, `records` oyun içi galibiyetleri, `responsive.txt` yerleşim ve menü kontrollerini içerir. `expansion-metrics.csv` yeni bölümlerin bağımsız denetimidir.

**Sonraki adım** Kullanıcının galeride işaretlediği bölüm numaralarını incele. Bir bölümün şekli değişirse `Tools/ShapesExpansion/subjects.json` içindeki sırasını koru, yalnız o kaydı yeniden üret, katalog denetimini tekrarla ve ilgili Unity görüntülerini yenile.

[1.000 bölümün açık/koyu Unity galerisi](http://127.0.0.1:8200/#%2Fcaptures%2FShapes1000%2Findex.html)

## 51–1000 silüet onayı

- [x] 19 Unity atlasında 51–1000 aralığını taradık. Kullanıcının belirttiği 21 zor örneği ayrı ayrı inceledik. 51, 55, 60, 67, 83, 85, 92 ve 100. bölümler karşılaştırma referansı olarak korundu.
- [x] Timsahın çenesini, dönme dolabın çemberini, cupcake'in kremasını ve koalanın yüz bölgelerini büyüttük. Belirgin bir şekle dönüşmeyen nesneler için yeni konular seçtik. Kampanya boyunca 104 yeni nesne, 9 yeniden çizim ve 154 renk ayrımı revizyonu hazırlandı. 683 bölüm mevcut hâliyle gösteriliyor.
- [x] Öneri verisindeki 950 benzersiz yerleşimi mevcut çözüm denetimiyle kontrol ettik. 35.289 ok, bölüm başına 30–40 ok. Ortalama çözüm derinliği ilk 100 ve son 50 bölümde sırasıyla 5,47 ve 12,62.
- [x] Yerel galeride özgün Unity çekimleriyle önerilen ok yolları yan yana. Açık ve koyu tema, masaüstü ve dar ekran, bölüm arama, örnek filtresi, isimleri gizleme ve inceleme işaretleri doğrulandı.
- [x] Onaylanan 267 bölümün paket kayıtları bire bir uygulandı. Genişlemedeki diğer 683 kayıt ve ilk 50 bölümün Unity varlıkları bayt düzeyinde karşılaştırıldı. Oyun kataloğu commit'i `08b9e2ee`.
- [x] Unity MCP üzerinden 1.000 bölümü hem açık hem koyu temada üç canla ve normal oklarla bitirdik. 74.210 atış, 2.000 gerçek Unity Game View çekimi ve Edit Mode katalog doğrulaması geçti. 1080 × 1920'de sahayla HUD'lar arasında en az 28,8 piksel kaldı. Oyuncu kaydı ve envanter yazımları denetlendi. Yeniden derleme 754. bölümde testi kesince doğrulanan kayıtlar korunarak kalan bölümler tamamlandı.
- [x] Aynı galeride eski ve yeni Unity çekimleri varsayılan görünüm. Onaylanan ok çizimleri bir düğmeyle açılabiliyor. Açık/koyu tema, ilk 50 bölüm, örnek bölümler ve son bölüm bağlantıları masaüstü ve dar tarayıcı genişliğinde doğrulandı.

Öneri aşaması için `Tools/ShapesExpansion/readable_proposal.py` kullanılır. Çıktılar `Captures/ShapesReadability` altında, kaynak çizimler ve inceleme notları `Tools/ShapesExpansion` altında. Önceki oyun paketinin SHA-256 değeri `9139fec9c3efefc2455213b7c16a1c6a2efdae5d4e91eb71b4beee0508618cb8`. Uygulanan paketin SHA-256 değeri `939a5ab166bc716d24910b560f437838355a5c6ae9cea5bc659a917ba424b052`.

Bu önizlemenin SHA-256 kayıtları `approved-candidate-subjects.json` için `6843e3a13a01cdaab3fde1728196e03f2fd586e48072ce1823dea8b924a4cc0a` ve `proposal-verification.json` için `5ffe5ae032f300fc0b6b007288c6f46e0d8ee50e8d56486fadf3f8618f9a2c3e`.

Öneriyi yeniden üretmek için [ARTWORK](../Tools/ShapesExpansion/ARTWORK.md) belgesindeki yerel kaynak JSON'larını `Captures/ShapesReadability/work` dizinine kopyala. Python ile `readable_proposal.py artwork` çalıştır, dizini mevcut `render_subjects.cjs` betiğine ver, ardından `readable_proposal.py stage` çalıştır. `build_boards.ps1` için `-Subjects Captures/ShapesReadability/work/new-layouts.json -Work Captures/ShapesReadability/work/parts` kullan. `readable_proposal.py publish` karşılaştırma sayfasını hazırlar.

[Silüet karşılaştırmasını aç](http://127.0.0.1:8200/#%2Fcaptures%2FShapesReadability%2Findex.html)

Sonraki çekim için Unity'de **Arrow Swarm → Puzzles → Review Shapes Silhouettes in Game View** komutunu çalıştır. Doğrulanan kayıtlar paket ve sahne izi eşleştiğinde yeniden kullanılabilir. `Tools/ShapesExpansion/publish_readable_unity.py` bütün sonuçlar doğrulandıktan sonra aynı galeriye yayınlar.
