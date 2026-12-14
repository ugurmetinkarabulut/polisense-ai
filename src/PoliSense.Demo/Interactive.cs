using System.Globalization;
using PoliSense.Core;

internal static class Interactive
{
    internal static void Run()
    {
        var (book, modelPath) = LocalWorkspace.Open();

        Console.WriteLine("PoliSense AI • Yerel ders demosu. Sadece örnek veri kullanın.");
        while (true)
        {
            Console.WriteLine("\n1 Müşteriler | 2 Müşteri ekle/düzenle | 3 Müşteri sil | 4 Poliçeler");
            Console.WriteLine("5 Poliçe ekle/düzenle | 6 Poliçe sil | 7 Yenileme listesi | 8 Öncelik tahmini | 0 Çıkış");
            try
            {
                switch (Ask("Seçim"))
                {
                    case "0": return;
                    case "1":
                        foreach (var c in book.Customers()) Console.WriteLine($"{c.Id}: {c.FullName}");
                        break;
                    case "2":
                        var customerId = OptionalId("Düzenlenecek müşteri numarası (yeni için boş)");
                        Console.WriteLine($"Müşteri kaydedildi: {book.SaveCustomer(Ask("Ad soyad"), customerId)}");
                        break;
                    case "3":
                        var removeCustomer = Number("Silinecek müşteri numarası");
                        if (Ask("Onaylıyor musunuz? (E/H)").Equals("E", StringComparison.OrdinalIgnoreCase))
                        {
                            book.DeleteCustomer(removeCustomer);
                            Console.WriteLine("Müşteri silindi.");
                        }
                        break;
                    case "4":
                        Print(book.Policies(OptionalId("Müşteri numarası (hepsi için boş)")));
                        break;
                    case "5":
                        var policyId = OptionalId("Düzenlenecek kayıt numarası (yeni için boş)");
                        var owner = Number("Müşteri numarası");
                        var number = Ask("Poliçe numarası");
                        var kind = (PolicyKind)Number("Tür (1 Trafik, 2 Kasko, 3 Konut, 4 Sağlık, 5 Diğer)");
                        var starts = Date("Başlangıç (yyyy-MM-dd)");
                        var expires = Date("Bitiş (yyyy-MM-dd)");
                        var delays = Number("Önceki gecikme sayısı");
                        var contacted = YesNo("Müşteriyle iletişime geçildi mi? (E/H)");
                        Console.WriteLine($"Poliçe kaydedildi: {book.SavePolicy(new(owner, number, kind, starts, expires, delays, contacted), policyId)}");
                        break;
                    case "6":
                        var removePolicy = Number("Silinecek poliçe kayıt numarası");
                        if (Ask("Onaylıyor musunuz? (E/H)").Equals("E", StringComparison.OrdinalIgnoreCase))
                        {
                            book.DeletePolicy(removePolicy);
                            Console.WriteLine("Poliçe silindi.");
                        }
                        break;
                    case "7":
                        var today = DateOnly.FromDateTime(DateTime.Today);
                        var days = Number("Kaç gün? (7, 14, 30; süresi dolanlar için 0)");
                        Print(days == 0 ? book.Expired(today) : book.Upcoming(today, days));
                        break;
                    case "8":
                        var id = Number("Poliçe kayıt numarası");
                        var policy = book.Policies().FirstOrDefault(p => p.Id == id) ?? throw new KeyNotFoundException("Poliçe bulunamadı.");
                        var result = RenewalModel.Predict(modelPath, policy, DateOnly.FromDateTime(DateTime.Today));
                        Console.WriteLine(result.Priority ? "Öncelikli takip" : "Rutin takip");
                        Console.WriteLine("Sentetik verili demo sonucu; gerçek yenileme olasılığı değildir.");
                        break;
                    default: Console.WriteLine("Listeden bir seçim yapın."); break;
                }
            }
            catch (EndOfStreamException) { return; }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException)
            { Console.WriteLine(ex.Message); }
        }
    }

    private static void Print(IReadOnlyList<PolicyRow> rows)
    {
        if (rows.Count == 0) Console.WriteLine("Kayıt bulunamadı.");
        foreach (var p in rows)
            Console.WriteLine($"{p.Id}: {p.Number} | {p.CustomerName} | {p.Kind} | Bitiş {p.ExpiresOn:yyyy-MM-dd}");
    }

    private static string Ask(string label)
    {
        Console.Write($"{label}: ");
        return Console.ReadLine()?.Trim() ?? throw new EndOfStreamException();
    }

    private static int ParseNumber(string value) => int.TryParse(value, out var n)
        ? n : throw new ArgumentException("Tam sayı girin.");
    private static int Number(string label) => ParseNumber(Ask(label));
    private static int? OptionalId(string label) => Ask(label) is { Length: > 0 } s ? ParseNumber(s) : null;
    private static DateOnly Date(string label) =>
        DateOnly.TryParseExact(Ask(label), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? date : throw new ArgumentException("Tarihi örnekteki gibi girin: 2027-01-15.");
    private static bool YesNo(string label) => Ask(label).ToUpperInvariant() switch
    {
        "E" => true, "H" => false, _ => throw new ArgumentException("E veya H girin.")
    };
}
