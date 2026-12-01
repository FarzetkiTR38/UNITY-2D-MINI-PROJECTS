# Savunma arka plan atlası

Onaylanan 31 arka plan `ee0c7a40` commit’iyle Savunma kataloğundaki mevcut `terrain.png` dokularına uygulandı. Kaynak çizimler mevcut 432×768 doku boyutuna ölçeklendi. Unity aynı sprite referansları, GUID’ler ve Android içe aktarma ayarlarıyla dokuları yükledi.

## Unity doğrulaması

- [x] 6, 11, 16, …, 156. bölümlerde 31 temanın her biri iki ekran oranında kaydedildi. 1080×1920 Türkçe ve Açık, 1080×2400 İngilizce ve Koyu tercihiyle çalıştırıldı.
- [x] Unity MCP üzerinden 1–161. bölümler yüklendi. Tarama 12 grid düzenini, 1–5 klasik aralığını ve 161. bölümde Kutup Gölü’yle döngünün tekrarlanmasını kapsadı.
- [x] 62 yeni karenin ortasındaki 500×500 grid alanı, Canlı Dünya kayıtlarıyla piksel piksel eşleşti. Unity canlı portal ve düşmanları, sağlık yazılarını ve HUD yerleşimini de kontrol etti.
- [x] Chrome galeride 124 önce ve sonra görüntüsünü açtı. Mobil tema seçicisi, çözünürlük seçimi, onay görseli ve çizim görünümü doğrulandı.

[Oyun içi görüntüleri ve öncesini aç](http://127.0.0.1:8200/#%2Fcaptures%2FDefenseSceneryApproval%2Findex.html)

Yerel Unity kareleri ve test çıktıları `Captures/DefenseSceneryApproval/native/` altında. Önceki dokuların yerel yedeği `Captures/DefenseSceneryApproval/work/pre-atlas/` altında. Galeri, görselleri yerel önizleme sunucusundan açar.

## Eski isabet videoları

- [x] Yeni zeminlerle 31 temanın tamamı, Mantar Korusu dahil, Unity MCP üzerinden 1080×1920 Game View’da yeniden kaydedildi. 386 gerçek isabet ve efektin göründüğü 1.319 kare doğrulandı. Efektler yol veya alt HUD ile çakışmadı.
- [x] Aynı galeride **İsabet videosu** ve **Yakın plan** seçenekleri eklendi. Chrome 31 tam sahne ve 31 yakın plan videonun tümünü oynattı ve seçilen zamana ilerledi.

Yerel MP4 dosyaları ve çekim özeti `Captures/DefenseSceneryApproval/native/hits/` altında. Kayıtlar arka plan parçacıklarının kaldırılmasından önceki oynanışı gösterir.

## Güncel isabet geri bildirimi

- [x] Arka plan isabet parçacıkları tüm Savunma temalarından kaldırıldı. Düşmanın kırmızı parlaması ve üzerindeki hasar sayısı çalışıyor.
- [x] Unity MCP ile 1080×1920 Game View’da 32, 6, 11, 61 ve 151. bölümlerde geçerli oklar ateşlendi. Her bölümde kırmızı düşman parlaması ve yükselen hasar sayısı aynı karede görüldü. Arka plan parçacığı oluşmadı. Oyuncu verileri ve ayarlar test sonunda geri yüklendi.

Beş oyun içi görüntü ve doğrulama raporu `Captures/DefenseSceneryApproval/native/hit-feedback-only/` altında. [Bambu Vadisi’nde vuruş anını aç](http://127.0.0.1:8200/captures/DefenseSceneryApproval/native/hit-feedback-only/level-032-bamboo-hit.png)

## Arka plan netliği

- [x] Onaylanan 31 dokuyu 864 × 1536 boyutuyla içe aktar. Sprite kimlikleri, bilinear filtre ve Android ASTC 8×8 biçimi korundu. Doku boyut sınırı 2048.
- [x] Unity MCP ile her temayı 1080 × 1920 Açık ve 1080 × 2400 Koyu tercihlerinde çek. 62 karenin ölçülen grid alanı önceki kayıtlarla piksel piksel eşleşti. 1–161. bölüm taraması geçti.
- [x] Galeride önceki kare, yeni Unity karesi ve onaylanan simülasyonu aç. [Arka plan netliği galerisi](http://127.0.0.1:8200/#%2Fcaptures%2FDefenseBackdropClarity%2Findex.html)

Android ASTC bloklarının toplam artışı 7,36 MiB. AAB indirme boyutu ölçülmedi. Bir sonraki arka plan revizyonunda `DefenseThemeArtImport` ayarlarını ve `DefenseThemesVerification.BeginTextReview` ile alınan iki çözünürlüğü kontrol et.

## HUD çerçeve parlaklığı önizlemesi

- [x] Unity MCP ile 31 temalı katalog, ilk beş klasik bölüm ve 56. bölümün Kaktüs Düzlüğü eşleşmesi doğrulandı. Ölçümler mevcut 1080 × 1920 ve 1080 × 2400 Unity çekimlerinden alındı.
- [x] 11 tema için yaklaşık %4–11 çerçeve koyulaştırması simüle edildi. 20 tema mevcut tonuyla karşılaştırmaya dahil. Kaktüs Düzlüğü'nün parlak çerçeve ölçümü 86,8 L* değerinden 78,7 L* değerine indi.
- [x] 62 görüntü çiftinde oyun alanı, başlık ve yıldızlar, yetenek ikonları ve duraklatma simgesinin pikselleri karşılaştırıldı. Tarayıcıda tüm temalar, iki çözünürlük, HUD yakın planı ve tam sahne doğrulandı.
- [x] Onaylanan 11 koyulaştırma değerini Savunma kataloğuna kaydettik. Mevcut shader bu değeri üst ve alt HUD ile duraklatma düğmesinin çerçevesine uyguluyor. Katalogda varsayılan değer 0.
- [x] Unity MCP ile 31 temanın 1080 × 1920 Türkçe/Açık ve 1080 × 2400 İngilizce/Koyu çekimlerini yeniledik. 1–161 arasındaki bölüm geçişleri, klasik bölümler ve 56. bölümün duraklat/devam kontrolü geçti. Test sonunda oyuncu ayarları ve editör oturumu geri yüklendi.
- [x] 62 Unity çekimi onaylanan parlaklıkla karşılaştırıldı. Kaktüs Düzlüğü iki çözünürlükte de 78,5 L* ölçüldü. Aynı galeri gerçek Unity karşılaştırmasını varsayılan açıyor ve simülasyonu da gösteriyor. Tarayıcıda 31 tema, iki çözünürlük, yakın plan ve tam sahne doğrulandı.

Önizleme `Tools/DefenseHudReview/render.py` ile yeniden üretilebilir. Uygulanması önerilen değerler ve kaynak kare izleri `Captures/DefenseHudReview/themes.json` dosyasında.

[HUD öncesi ve sonrası Unity çekimlerini aç](http://127.0.0.1:8200/#%2Fcaptures%2FDefenseHudReview%2Findex.html)

Sonraki ton revizyonunda ilgili katalog kaydının `_rimSoftening` değerini güncelle. Unity'de `DefenseThemesVerification.BeginTextReview` ile iki çözünürlüğü ve `BeginSweep` ile bölüm geçişini denetle. `Tools/DefenseHudReview/publish_native.py` yeni çekimleri onay referansıyla karşılaştırıp galeriye ekler.
