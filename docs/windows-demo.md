# Lisanslı Windows ortamında doğrulama

`PoliSense.Desktop` .NET 10 WinForms projesidir ve `DevExpress.Win.Grid` paketini ister. Ana `PoliSense.slnx` dosyası DevExpress gerektirmeyen çekirdek/konsol çözümüdür.

1. Lisanslı Windows bilgisayarda Visual Studio .NET masaüstü geliştirme araçlarının ve .NET 10 SDK'nın hazır olduğunu doğrula.
2. DevExpress paket kaynağını yalnızca [resmi DevExpress NuGet yönergesine](https://docs.devexpress.com/GeneralInformation/116042/nuget) göre, yerel kullanıcı ayarlarında yapılandır. Lisans ve kişisel paket kaynağı bilgilerini repoya koyma. Proje varsayılanı DevExpress 26.1.6; farklı bir lisanslı .NET 10 uyumlu sürüm gerekiyorsa `DevExpressVersion` özelliğini o sürümle ver. [Uyumluluk tablosu](https://docs.devexpress.com/WindowsForms/401191/dotnet-core-support).
3. Repo kökünde `dotnet run --project src/PoliSense.Desktop` komutunu çalıştır. Visual Studio kullanıyorsan `PoliSense.Desktop.csproj` dosyasını açıp projeyi başlat.

## Kabul provası

- [ ] Uygulama açılıyor, Müşteriler ve Poliçeler sekmesi görünür.
- [ ] Kurmaca bir müşteri ve ona ait iki poliçe eklenir. İkinci poliçeye aynı numara verilirse kayıt engellenir.
- [ ] Bitişi bugün +7 ve bugün +8 olan iki poliçe eklenir. 7 günlük listede yalnız ilki, 14 günlük listede ikisi görünür. Süresi geçmiş kayıt ayrı filtrede görünür.
- [ ] Bir poliçe seçilip “Önceliği göster” çalıştırılır. Sonuç yanında sentetik veri uyarısı görünür.
- [ ] Poliçesi bulunan müşteriyi silme isteği kayıtları bozmaz.
- [ ] Uygulama kapatılıp açıldığında kayıtlar geri gelir. Paketler ve model dosyası hazırken internet kapalıyken de tahmin alınır.

Bu liste yapılacak Windows doğrulamasıdır, tamamlanmış bir test raporu değildir. Uygulamada örnek veri dışında bilgi kullanma.
