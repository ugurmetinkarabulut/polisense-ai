# PoliSense AI

Müşteri ve sigorta poliçesi takibi üzerine C# dönem projesi. Bitiş tarihi yaklaşan poliçeleri listeler ve küçük bir yerel ML.NET modeliyle takip önceliği gösterir. Bu aşama bağımsız çalışır; Insurance Tracker entegrasyonu sonraya bırakıldı.

## Hızlı başlangıç

.NET 10 SDK gerekir. İlk paket indirmesi tamamlandıktan sonra konsol, veritabanı ve model internet veya API anahtarı gerektirmez.

```sh
dotnet restore PoliSense.slnx
dotnet run --no-restore --project src/PoliSense.Demo
dotnet run --no-restore --project src/PoliSense.Demo -- --interactive
```

Parametresiz komut geçici, kurmaca kayıtlarla otomatik kontrol yapar ve geçici dosyaları temizler. `--interactive` gerçek konsol menüsünü açar. Örneğin önce `2` ile bir örnek müşteri ekle, `5` ile o müşteriye bir poliçe bağla, `7` ile yenileme listesine bak ve `8` ile tahmin al. Çıkıp yeniden açtığında menü kayıtları korur. Uygulama yerel verilerini kullanıcı veri klasöründe `PoliSenseAI/v2` altında tutar; bu klasöre gerçek müşteri bilgisi koyma.

## DevExpress masaüstü

`src/PoliSense.Desktop` içinde XtraForm, GridControl ve DevExpress düzenleyicileriyle yazılmış Windows arayüzü var. Çekirdek çözümden ayrı tutuldu. **Linux üzerinde Windows hedefli derleme denemesi, lisans tanıları DX1000 ve DX1001 nedeniyle geçmedi. Windows üzerinde çalıştırma doğrulanmadı.** Lisanslı kurulum ve ekran testi adımları: [Windows demosu](docs/windows-demo.md).

## Çekirdek

- **Müşteri ve poliçe:** Bir müşteriye birden fazla poliçe bağlanır. Müşteri/poliçe ekleme, listeleme, düzenleme ve silme ayrı işlemlerdir. Poliçesi olan müşteri silinmez; poliçe numarası benzersizdir. EF Core ve yerel SQLite kullanılır. Önceki prototip kalıcı veri üretmiyordu; bu sürüm ayrı `v2` klasörünü açar, eski dosyayı taşımaya çalışmaz.
- **Yenileme listesi:** Bugün ve bitiş günü dahil 7/14/30 gün; süresi dolan poliçeler ayrı.
- **ML.NET:** `RenewalModel.Train` 480 sentetik örnekle lojistik regresyon eğitir. Ayrı 120 örnekle 14 gün kuralına karşı test eder. `Predict` diskteki modeli yükleyip kalan gün, önceki gecikme ve iletişim durumunu kullanır. Eğitim ve tahmin harici servise veri göndermez.
- **Ölçüm:** Linux x64 ve .NET SDK 10.0.405 ile otomatik kontrollerde doğruluk %80,8, F1 0,848; 14 gün kuralı %69,2. Bu sonuç, kurmaca senaryoyu öğrenme ölçümüdür; gerçek yenilemeleri öngördüğü anlamına gelmez.

## Bir dakikada anlatım

Form veya menü, müşteri numarası ve poliçe detaylarını `PolicyBook.SavePolicy` metoduna yollar. Metot zorunlu alanları ve müşteri bağlantısını doğrular, EF Core kaydı SQLite'a yazar. Tahmin düğmesi poliçe kaydını alır ve kayıtlı modeli çağırır. Küçük deneme: `Interactive.cs` üzerinden 7 günlük eşiğin tam sınırına örnek poliçe ekleyip 7 ve 14 günlük listeleri kıyasla.

AI araç desteği: İlk çatı, demo ve test akışı AI desteğiyle hazırlandı. Teslimden önce kodu ve tasarım kararlarını inceleyip kendi doğrulamanı ekle. Bu sürümde çok kullanıcılı erişim, üretim veritabanı, bulut ve Insurance Tracker entegrasyonu yok.
