using PoliSense.Core;

if (args is ["--interactive"])
{
    Interactive.Run();
    return;
}
if (args.Length != 0)
{
    Console.Error.WriteLine("Kullanım: parametresiz otomatik kontrol, --interactive ile menü.");
    Environment.ExitCode = 2;
    return;
}

var directory = Directory.CreateTempSubdirectory("polisense-");
var dbPath = Path.Combine(directory.FullName, "demo.db");
var modelPath = Path.Combine(directory.FullName, "renewal-model.zip");
var today = new DateOnly(2026, 12, 14);

try
{
    var book = new PolicyBook(dbPath);
    book.Initialize();
    var first = book.SaveCustomer("Örnek Müşteri A");
    var second = book.SaveCustomer("Örnek Müşteri B");
    Reject<ArgumentException>(() => book.SaveCustomer(" "));
    var urgent = book.SavePolicy(Draft(first, "DEMO-001", -5, 5, false));
    var routine = book.SavePolicy(Draft(second, "DEMO-002", 58, 0, true));
    book.SavePolicy(Draft(first, "DEMO-003", 0, 1, false));
    book.SavePolicy(Draft(first, "DEMO-004", 7, 1, false));
    book.SavePolicy(Draft(first, "DEMO-005", 8, 1, false));
    book.SavePolicy(Draft(second, "DEMO-006", 14, 1, false));
    book.SavePolicy(Draft(second, "DEMO-007", 30, 1, false));

    Require(book.Policies(first).Count == 4, "Bir müşteriye birden fazla poliçe bağlanamadı.");
    Require(book.Upcoming(today, 7).Select(p => p.Number).SequenceEqual(["DEMO-003", "DEMO-004"]),
        "7 günlük listenin sınırları yanlış.");
    Require(book.Upcoming(today, 14).Last().Number == "DEMO-006", "14 günlük liste yanlış.");
    Require(book.Upcoming(today, 30).Last().Number == "DEMO-007", "30 günlük liste yanlış.");
    Require(book.Expired(today).Single().Id == urgent, "Gecikmiş poliçe listesi yanlış.");
    Reject<ArgumentException>(() => book.Upcoming(today, 9));
    Reject<ArgumentException>(() => book.SavePolicy(Draft(first, "BAD-DATE", 8, 0, false)
        with { StartsOn = today.AddDays(8) }));
    Reject<KeyNotFoundException>(() => book.SavePolicy(Draft(int.MaxValue, "BAD-OWNER", 8, 0, false)));
    Reject<InvalidOperationException>(() => book.SavePolicy(Draft(first, " demo-001 ", 8, 0, false)));
    Reject<InvalidOperationException>(() => book.DeleteCustomer(first));

    var metrics = RenewalModel.Train(modelPath);
    Require(File.Exists(modelPath) && metrics.TrainCount == 480 && metrics.TestCount == 120,
        "Model kaydı veya veri ayrımı başarısız.");
    Console.WriteLine($"Sentetik test: doğruluk {metrics.Accuracy:P1}, F1 {metrics.F1:F3}; 14 gün kuralı {metrics.DateRuleAccuracy:P1}");
    var reopened = new PolicyBook(dbPath);
    var urgentResult = RenewalModel.Predict(modelPath, reopened.Expired(today).Single(), today);
    var routineResult = RenewalModel.Predict(modelPath, reopened.Policies(second).Single(p => p.Id == routine), today);
    Require(urgentResult.Priority && !routineResult.Priority && urgentResult.Probability > routineResult.Probability,
        "İki uç örnek beklenen biçimde ayrılmadı.");
    Console.WriteLine("DEMO-001: öncelikli, DEMO-002: rutin takip.");

    reopened.SaveCustomer("Örnek Müşteri B (güncel)", second);
    reopened.SavePolicy(Draft(second, "DEMO-002", 58, 1, true), routine);
    reopened.DeletePolicy(urgent);
    var removable = reopened.SaveCustomer("Geçici örnek");
    reopened.DeleteCustomer(removable);
    var final = new PolicyBook(dbPath);
    var updated = final.Policies(second).Single(p => p.Id == routine);
    Require(updated.PreviousRenewalDelays == 1 && updated.CustomerName == "Örnek Müşteri B (güncel)" &&
            final.Expired(today).Count == 0 && final.Customers().Count == 2,
        "Güncelleme veya silme yeni oturumda korunmadı.");
    Console.WriteLine("Başarılı: müşteri ve poliçe, referans koruması, 7/14/30 günlük listeler, kalıcılık ve yerel tahmin.");
}
finally
{
    Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    directory.Delete(recursive: true);
}

PolicyDraft Draft(int customer, string number, int days, int delays, bool contacted) =>
    new(customer, number, PolicyKind.Kasko, today.AddYears(-1), today.AddDays(days), delays, contacted);

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static void Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new Exception($"Beklenen hata oluşmadı: {typeof(T).Name}.");
}
