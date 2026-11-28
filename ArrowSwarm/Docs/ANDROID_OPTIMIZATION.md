# Android paket boyutu ve ok hareketi

## Kontrol listesi

- [x] ARM64, sürüm 1.2.1 ve sürüm kodu 6 ile karşılaştırma AAB’si al. Önceki paket 81.991.895 bayt.
- [x] Noto Sans JP ve KR yüzlerini Unity’nin kullandığı varsayılan Thin ağırlığına sabitle. Karakter kapsamı, glif çizgileri, yatay/dikey metrikler ve şekillendirme tabloları korunuyor. FreeType 79.812 glif karşılaştırmasında ve Unity FontEngine 108 yerel örnekte eşleşme verdi.
- [x] TextMesh Pro örneklerini otomatik Resources paketlemesinden çıkar. Oyunun açıkça referans verdiği Roboto fallback’i aynı GUID ile oyuna giriyor.
- [x] Savunma’da uçan okun baş/kuyruk segmentlerini önbellekle ve yalnızca görünen gövde aralığını işle. Unity MCP’de 150. bölüm profil kaydı, sekmeden sonra konum, ve gerçek galibiyet/yenilgi sonu geçti.
- [x] Şekiller ve Renk Değişimi’nde hareketli ok noktalarını tek LineRenderer çağrısıyla aktar. Unity’de 32.000 poz önceki koordinatlarla aynı ve ölçülen 4.000 çağrıda yeni çizim GC tahsisi sıfır. Şekiller’in 50 bölümü ile iki bulmaca modunun hareket/roket/rotasyon testleri geçti.
- [x] Son yerel AAB’yi aynı seçeneklerle ölç. Bundletool doğrulaması geçti. Paket adı, sürüm kodu ve ARM64 mimarisi aynı. İki Noto yüzü ve oyunun kullandığı Roboto fallback dosyası pakette.

## Yeniden ölçme

Unity 6000.3.18f1 Android hedefinde etkin beş yayın sahnesi ile development kapalı, `BuildOptions.DetailedBuildReport` kullanıldı. İki ölçüm paketi de yerel Android debug anahtarıyla oluşturuldu. Dağıtım paketinin mevcut anahtarla imzalanması ayrı bir adım.

| Ölçüm | Önce | Sonra |
| --- | ---: | ---: |
| Yerel AAB | 81.991.895 bayt | 75.888.150 bayt |
| Savunma Lv.150 Profiler, ok hareketi işlem süresi / kare | 0,187 ms | 0,181 ms |
| Şekiller, 4.000 izole çizim çağrısı medyanı | 9,36 ms | 1,38 ms |
| Renk Değişimi, 4.000 izole çizim çağrısı medyanı | 36,38 ms | 3,19 ms |

AAB %7,44 küçüldü. Her iki derlemede sıfır hata ve 39 uyarı kaydedildi. Ayrı çizim ölçümleri çağrı maliyetini, Savunma örneği 720×1600 editör profilindeki oyun işaretçisini ölçer.

`Captures/AndroidOptimization` altında paket özeti ve asset dökümü, Savunma önce/sonra Profiler raporları, glif metrikleri, Şekiller tam koşusu ve hareket testleri bulunur. AAB boyutu yerel dosya boyutudur. Unity ölçümleri editörde alındı ve fiziksel cihaz FPS’sini ölçmez.

Sonraki adım yayın alınacağı zaman mevcut dağıtım anahtarıyla AAB oluşturmak. Cihaz FPS’si ölçülecekse aynı bölüm ve kamera ayarlarıyla mobil Profiler kullan.
