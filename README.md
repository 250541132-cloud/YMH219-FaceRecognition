# YMH219-FaceRecognition

OpenCvSharp kullanılarak geliştirilmiş, Haar Cascade ile yüz algılama ve histogram tabanlı basit yüz tanıma yapan bir Windows Forms uygulamasıdır. Nesne Tabanlı Programlama (YMH 219) dersi ek uygulama ödevi kapsamında hazırlanmıştır.

## Kullanılan Teknolojiler / NuGet Paketleri

- C# / .NET (Windows Forms)
- OpenCvSharp4
- OpenCvSharp4.Extensions
- OpenCvSharp4.runtime.win
- Haar Cascade modeli: `haarcascade_frontalface_default.xml`

## Kurulum ve Çalıştırma

1. Repoyu klonlayın: `git clone https://github.com/250541132-cloud/YMH219-FaceRecognition.git`
2. `YMH219-FaceRecognition.sln` dosyasını Visual Studio ile açın.
3. NuGet paketleri otomatik geri yüklenir (gerekirse **Çözüm → NuGet Paketlerini Geri Yükle**).
4. `Models\haarcascade_frontalface_default.xml` dosyası derleme sırasında çıktı klasörüne kopyalanır.
5. **F5** ile uygulamayı çalıştırın.

## Kullanım

1. **Kamera Başlat** veya **Görüntü Seç** ile bir görüntü kaynağı belirleyin.
2. Yüz algılandığında yeşil dikdörtgen ile işaretlenir.
3. Kişi etiketi yazıp **Örnek Ekle** düğmesine basarak o yüzü örnek kümeye ekleyin (her etiket için birkaç örnek önerilir).
4. En az iki farklı etiket eklendikten sonra uygulama yüzü tanır; tahmin edilen etiket ve güven skoru hem yüzün üstünde hem sağdaki sonuç alanında gösterilir.

## Temel Özellikler

- Kamera başlatma/durdurma ve dosyadan görüntü seçme
- Haar Cascade ile yüz algılama ve dikdörtgenle işaretleme
- Yerel örnek kümesi oluşturma (en az iki etiket)
- Hücre bazlı histogram karşılaştırması ile tanıma, etiket ve güven skoru gösterimi
- Tanınmayan yüzler için "Bilinmiyor" sonucu
- Kamera açılamazsa veya model dosyası bulunamazsa kullanıcıya hata mesajı

## Ekran Görüntüleri

| Yüz algılama ve tanıma (Kisi1) | İkinci etiket ile tanıma (Kisi3) |
|---|---|
| ![Ekran 1](docs/ekran1.png) | ![Ekran 2](docs/ekran2.png) |

> **Ekran görüntülerindeki yüzler gerçek kişilere ait değildir.** Gizlilik (KVKK) ve föydeki "izinsiz kimlik takibi yapılmaz" kuralı gereği, https://thispersondoesnotexist.com sitesinden alınan, yapay zekâ (StyleGAN) ile üretilmiş iki yüz kullanılmıştır. Her biri **Görüntü Seç** ile açılıp **Örnek Ekle** ile "Kisi1" ve "Kisi3" etiketleriyle kaydedilmiş, ardından tanıma test edilmiştir. Test aynı görüntülerle yapıldığı için güven %100 çıkmaktadır; kamerayla farklı açı ve ışıkta alınan örneklerde değer daha düşük olur.

**Model dosyası bulunamadığında kullanıcıya gösterilen hata:**

![Model dosyası bulunamadı hatası](docs/ekran3.png)

## Bilinen Sınırlamalar / Geliştirme Notları

- Tanıma, hücre bazlı histogram karşılaştırmasıyla yapılır; ışık ve yüz açısına duyarlıdır. Her etiket için farklı açılardan birkaç örnek önerilir.
- Haar Cascade yalnızca öne bakan yüzleri iyi algılar.
- Güven yüzdesi bir benzerlik skorudur, olasılık değildir.
- Eklenen örnek yüzler uygulamanın çalıştığı klasördeki `Samples` dizininde tutulur ve repoya dahil değildir; uygulama yeni bir bilgisayarda ilk açıldığında örnekleri yeniden eklemek gerekir.
- Çalışma yalnızca ders kapsamında, yerel ve yapay zekâ üretimi örneklerle yapılmıştır.

## Öğrenci

**Ad Soyad:** ....................

**Öğrenci No:** ....................
