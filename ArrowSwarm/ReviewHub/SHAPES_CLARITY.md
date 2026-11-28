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
