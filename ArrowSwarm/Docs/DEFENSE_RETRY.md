# Savunma bölümünü yeniden oynatma

- [x] Üretilen son Savunma tahtasını yerel bir kayıt yuvasına yaz. Kayıt ok yollarını, yönleri, palet indekslerini ve bölümün dalga ayarlarını içerir.
- [x] Aynı tahtadan her deneme için ayrı oyun verisi kur. Aktif denemedeki oklar, canlar ve ödül sahipliği yeni denemeye taşınmaz.
- [x] Başka bir Savunma bölümü başarıyla oluşturulunca önceki tahtanın yerini alsın. Editör önizlemeleri normal oyuncu kaydı yerine kendi tek yuvasını kullanır.
- [x] Unity MCP ile 0, 1, 5, 110, 111, 160, 161 ve 1000. bölümlerin ok verisini karşılaştır. Aynı bölüm ikinci kez yüklendiğinde rastgele üretici kullanılmadı.
- [x] Unity MCP ile yenilgi panelinden 110. bölümü yeniden başlat. İki 1080×1920 oyun içi çekim piksel piksel eşleşti.
- [x] Kazanma panelinden 111'e geç, duraklatma panelinden yeniden başlat ve 110'a dön. 111 kaydı 110'un yerini aldı ve 110'a sonraki dönüşte yeni bir tahta üretildi.
- [x] Yerel kayıttan bellekteki veri olmadan yeniden yüklemeyi, gecikmiş ödülün engellenmesini ve oyuncu verisi sıfırlanırken kaydın silinmesini doğrula.
- [x] Unity MCP ile editörü tamamen kapatıp yeni bir Unity sürecinde 110. bölümü Oyna düğmesiyle aç. Yeni süreç Play Mode öncesinde aynı kaydı okudu. 105 ok, canlar ve dalga ayarları eşleşti. Üretici çalışmadı ve iki 1080×1920 çekim piksel piksel aynı çıktı.

Tekrar Dene düğmesi aktif denemenin bölüm numarasını kullanır. Normal menüden gelen seçim mevcut bölüm yükleme akışını kullanır.

[Unity çekimleri ve test günlüğü](http://127.0.0.1:8200/#%2Fcaptures%2FDefenseRetryReview%2Findex.html)
