# ArrowSwarm · Yayın uygulama kaydı

23 Kasım 2026 · Başlangıç trafiği için çalışan adres [ArrowSwarm tanıtım sayfası](https://farzetkigames.com.tr/arrowswarm).

| İş | Durum | Kanıt |
| --- | --- | --- |
| [x] Geçerli Android kimliği | Yerel 1.1.1 AAB manifestinde `com.farzetkigames.arrowswarm` doğrulandı. Unity ayarında sürüm kodu 5. | `Builds/ArrowSwarm v1.1.1.aab`, `ProjectSettings/ProjectSettings.asset` |
| [x] SEO ve paylaşım kartı | Canlı oyun sayfası kendi canonical adresini, başlığını, mod açıklamalarını ve oyun şemasını ilk HTML’de sunuyor. İlk HTML’deki genel stüdyo kartı, hazır ArrowSwarm grafiğiyle değişti. | Site commit’i `e9908fb`, [oyun sayfası](https://farzetkigames.com.tr/arrowswarm), [paylaşım görseli](https://farzetkigames.com.tr/arrowswarm/assets/share.jpg) |
| [x] Teste ilgi bildirme | Oyun sayfasındaki test düğmesi, stüdyonun mevcut iletişim formunu ArrowSwarm mesajı hazır halde açar. Tarayıcıda açılış ve hazır mesaj doğrulandı. | Site commit’i `ef5a460`, [iletişim yolu](https://farzetkigames.com.tr/contact?topic=arrowswarm-test) |
| [x] İlk tanıtım videosu | Penguen bulmacası oyunun kendi sayfasında yayımlandı. Alt menüdeki boş bağlantılar çalışan iletişim ve GitHub yollarıyla değiştirildi. | Site commit’i `cd1ec72`, [canlı oyun sayfası](https://farzetkigames.com.tr/arrowswarm), [canlı MP4](https://farzetkigames.com.tr/arrowswarm/assets/penguin.mp4) |
| [x] İlk üç organik içerik | Hazır görüntülerden Penguen, Renk Değişimi ve Savunma için kurulum çağrısı çıkarılmış sessiz dikey MP4’ler hazır. | [Klipler ve paylaşım metinleri](http://127.0.0.1:8200/#%2Fcaptures%2FMarketingLaunchReady%2Findex.html) |
| [x] İlk ölçüm kaydı | Aynı içeriğin 24 ve 72 saatlik platform verileri için kayıt hazır. | [Organik takip tablosu](../09_Analytics/ORGANIC_START.csv) |
| [ ] Play Console güncel durum | Kimlik doğrulama ekranı açıldı. Herkese açık ürün URL’si oturumsuz kontrolde HTTP 404 döndü, test URL’si Google oturumu istedi. Üretim erişimi ve mevcut test sürümü Console oturumunda doğrulanacak. | [Google Play ürün URL’si](https://play.google.com/store/apps/details?id=com.farzetkigames.arrowswarm) · [Test erişimi](https://play.google.com/apps/testing/com.farzetkigames.arrowswarm) |
| [ ] İlk organik gönderiler | Klip ve metin hazır. Doğru stüdyo hesabında paylaşım sonrası gönderi URL’leri ve 24/72 saat verisi eklenir. | [İlk paylaşım paketi](http://127.0.0.1:8200/#%2Fcaptures%2FMarketingLaunchReady%2Findex.html) |
| [ ] Genel yayına geçiş | Hedef pazarda Play ürün sayfası ve kurulum doğrulanınca mağaza düğmesi ve son çağrı açılır. Aynı gün mağaza ziyaretleri ve edinmeler baz alınır. | [TR/EN mağaza paketi](ReleaseKit_20261118/index.html) · [Play üretim süreci](https://support.google.com/googleplay/android-developer/answer/14151465) |

## İlk üç içerik

1. **Penguen, Şekiller 2** · 11,3 sn · Hangi okun önce çıkacağını sor. Oyunu ilk defa gören birine mekanik tek bakışta anlaşılır.
2. **Son iki ok, Renk Değişimi 5** · 14,3 sn · Dönüşten hemen önce tahmin al. Oyunu diğer yön bulmacalarından ayıran kuralı göster.
3. **İpucu ve son atış, Savunma 8** · 17 sn · İpucunun gösterdiği açık ok ve gökkuşağı finali üzerinden atış sırasını anlat.

Çıktılar 720×1280 H.264. Gönderi eşleşmeleri sırasıyla `ShapesShorts_20261118/L02`, `ColorShiftSeries_20261118/L05` ve `DefenseSeries01_20261115/L08`, hepsi `05_Reels` altında. Kaynak videolar bu sürelerde kesildi, ses kanalı çıkarıldı ve tam çözme testi geçti. Üçü de bölüm sonucu ekranında bitiyor.

Yayından 24 ve 72 saat sonra aynı platformda erişimi, ortalama izlenmeyi, anlamlı yorumları ve raporlanan bağlantı tıklamalarını kaydet. İzlenme süresini klip süresine bölerek farklı uzunlukları karşılaştır. Hesaba göre rapor sunulmayan hücreler boş kalır. İkinci turdaki açılış fikrini bu verilerle seç.

Üretim doğrulandıktan sonra mağaza görseli deneyinde tek değişken olarak ilk ekran görüntüsünü değiştir. Başlangıç için Şekiller ve gerçek Savunma karesi adayları [burada](http://127.0.0.1:8200/#%2Fcaptures%2FPlayerExperience%2Fstore.html). [Google Play mağaza deneyleri](https://support.google.com/googleplay/android-developer/answer/12053285)

**Console açıldığında ilk kontrol.** Dashboard ve test şeridindeki etkin sürüm, katılımcı koşulu ve üretim erişimini kaydet. UMP paketi ile çalışan reklam izin akışı ayrı şeyler. Güncel kaynakta `ConsentInformation.Update` ve `CanRequestAds` çağrıları görülmediğinden reklam izin davranışını gerçek cihazda ve uygulanabilir bölgede doğrula. [AdMob Unity gizlilik akışı](https://developers.google.com/admob/unity/privacy)
