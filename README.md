# PoliSense AI

Sigorta poliçelerini kaydetme ve yenileme takibini önceliklendirme üzerine ders projesi. Bu ilk commit arayüz değil, daha sonra DevExpress WinForms ekranına bağlanacak çekirdek ve komut satırı demosudur. Bu sürüm bağımsız çalışır. Hedef, ileride yerel tahmin çekirdeğini Insurance Tracker'a bağlayarak yenileme önceliğini orada göstermek. Henüz entegrasyon yapılmadı.

## Çalıştırma

.NET 10 SDK gerekir. İlk paket indirmesi tamamlandıktan sonra eğitim ve tahmin harici bir API kullanmaz.

```sh
dotnet restore PoliSense.slnx
dotnet run --no-restore --project src/PoliSense.Demo
```

Demo iki kurmaca poliçeyi geçici SQLite veritabanına ekler. Kayıt doğrulaması ve tekrarlı poliçe numarasının reddi kontrol edilir. ML.NET modeli geçici diske kaydedilir ve iki tahmin için yeniden yüklenir. Demo güncelleme ve silmeyi de yeni veritabanı oturumunda kontrol eder. Sonunda geçici dosyalar temizlenir.

## Akış

1. `Policy.SetDetails` girişleri doğrular. `PolicyContext` EF Core ile SQLite'a kaydeder.
2. `RenewalModel.Train` kurmaca 480 kayıtla lojistik regresyon eğitir. Ayrı tohumla üretilen 120 kaydı yalnızca değerlendirmede kullanır ve 14 günlük basit kuralla karşılaştırır.
3. `RenewalModel.Predict` poliçenin kalan gününü, önceki gecikme sayısını ve iletişim durumunu kullanır. Model bir yenileme sonucu ya da sigorta tavsiyesi vermez. Sentetik verideki başarı, gerçek müşterilerdeki başarıyı göstermez.

Kendi başına denemek için `Program.cs` içinde DEMO-002'nin bitiş gününü değiştir ve sonucu gözle. Otomatik kontrolü bozmadan deney yapmak için ayrı bir üçüncü örnek ekleyebilirsin.

## Sonraki adım ve sınırlar

- Lisanslı DevExpress WinForms arayüzüne poliçe listesi, düzenleme formu ve tahmin düğmesi bağlamak.
- Windows'ta lisanslı kurulumla gerçek ekranı ve yeniden başlatma sonrası kalıcılığı doğrulamak.
- Şimdilik kayıtlar tek tabloda; bağımsız müşteri tablosu, kullanıcı yetkileri ve üretim veritabanı geçişi yok. SQLite sadece yerel başlangıç içindir; varsa onaylı PostgreSQL kapsamının yerine geçmiş sayılmaz.
- Gerçek poliçe ve müşteri verisi eklemeyin. Bulut dağıtımı, API anahtarı ve gerçek veri bu commit'in kapsamı dışında.

AI araç desteği: İlk çatı, demo ve test akışı AI desteğiyle hazırlandı. Teslimden önce kodu ve tasarım kararlarını inceleyip kendi doğrulamanızı ekleyin.

## İlk doğrulama

.NET SDK 10.0.405 ile Linux x64: çözüm 0 uyarı ve 0 hatayla derlendi. Konsol demosu geçti; sentetik testte doğruluk %80,8, F1 0,848 ve 14 gün kuralı %69,2 çıktı. DevExpress/Windows ekranı bu aşamada yok ve doğrulanmadı.
