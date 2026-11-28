# Savunma arka plan atlası

Onaylanan 31 arka plan `ee0c7a40` commit’iyle Savunma kataloğundaki mevcut `terrain.png` dokularına uygulandı. Kaynak çizimler mevcut 432×768 doku boyutuna ölçeklendi. Unity aynı sprite referansları, GUID’ler ve Android içe aktarma ayarlarıyla dokuları yükledi.

## Unity doğrulaması

- [x] 6, 11, 16, …, 156. bölümlerde 31 temanın her biri iki ekran oranında kaydedildi. 1080×1920 Türkçe ve Açık, 1080×2400 İngilizce ve Koyu tercihiyle çalıştırıldı.
- [x] Unity MCP üzerinden 1–161. bölümler yüklendi. Tarama 12 grid düzenini, 1–5 klasik aralığını ve 161. bölümde Kutup Gölü’yle döngünün tekrarlanmasını kapsadı.
- [x] 62 yeni karenin ortasındaki 500×500 grid alanı, Canlı Dünya kayıtlarıyla piksel piksel eşleşti. Unity canlı portal ve düşmanları, sağlık yazılarını ve HUD yerleşimini de kontrol etti.
- [x] Chrome galeride 124 önce ve sonra görüntüsünü açtı. Mobil tema seçicisi, çözünürlük seçimi, onay görseli ve çizim görünümü doğrulandı.

[Oyun içi görüntüleri ve öncesini aç](http://127.0.0.1:8200/#%2Fcaptures%2FDefenseSceneryApproval%2Findex.html)

Yerel Unity kareleri ve test çıktıları `Captures/DefenseSceneryApproval/native/` altında. Önceki dokuların yerel yedeği `Captures/DefenseSceneryApproval/work/pre-atlas/` altında. Galeri, görselleri yerel önizleme sunucusundan açar.

Bu çalışma tamamlandı. Bir tema için düzenleme istenirse galerideki temanın mevcut dokusunu ve iki çözünürlükteki Unity karelerini temel al.
