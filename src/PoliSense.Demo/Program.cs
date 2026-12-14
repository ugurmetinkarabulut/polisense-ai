using Microsoft.EntityFrameworkCore;
using PoliSense.Core;

// Her koşu kendi geçici alanını kullanır; kullanıcı dosyaları üzerinde değişiklik yapmaz.
var directory = Directory.CreateTempSubdirectory("polisense-");
var dbPath = Path.Combine(directory.FullName, "demo.db");
var modelPath = Path.Combine(directory.FullName, "renewal-model.zip");
var today = new DateOnly(2026, 12, 14);

try
{
    using (var db = new PolicyContext(dbPath))
    {
        db.Database.EnsureCreated();
        var urgent = MakePolicy("DEMO-001", "Örnek Müşteri A", -5, 5, false);
        var routine = MakePolicy("DEMO-002", "Örnek Müşteri B", 58, 0, true);
        db.Policies.AddRange(urgent, routine);
        Require(db.SaveChanges() == 2, "İki kayıt oluşturulamadı.");

        Reject<ArgumentException>(() => urgent.SetDetails("DEMO-001", "", today, today, 5, false));
        Reject<ArgumentException>(() => urgent.SetDetails("DEMO-001", "Örnek", today, today, 5, false));
        db.Policies.Add(MakePolicy("demo-001", "Tekrarlı kayıt", 8, 0, false));
        Reject<DbUpdateException>(() => db.SaveChanges());
    }

    var metrics = RenewalModel.Train(modelPath);
    Require(File.Exists(modelPath) && metrics.TrainCount == 480 && metrics.TestCount == 120,
        "Model kaydı veya veri ayrımı başarısız.");
    Console.WriteLine($"Sentetik test: doğruluk {metrics.Accuracy:P1}, F1 {metrics.F1:F3}; 14 gün kuralı {metrics.DateRuleAccuracy:P1}");

    using (var db = new PolicyContext(dbPath))
    {
        var urgent = db.Policies.Single(p => p.Number == "DEMO-001");
        var routine = db.Policies.Single(p => p.Number == "DEMO-002");
        var urgentResult = RenewalModel.Predict(modelPath, urgent, today);
        var routineResult = RenewalModel.Predict(modelPath, routine, today);
        Require(urgentResult.Priority && !routineResult.Priority &&
                urgentResult.Probability > routineResult.Probability, "İki uç örnek beklenen biçimde ayrılmadı.");
        Console.WriteLine($"{urgent.Number}: öncelikli, {routine.Number}: rutin takip.");
        routine.SetDetails(routine.Number, "Örnek Müşteri B", routine.StartsOn, routine.ExpiresOn, 1, true);
        db.Policies.Remove(urgent);
        Require(db.SaveChanges() == 2, "Güncelleme veya silme kaydedilemedi.");
    }
    using (var db = new PolicyContext(dbPath))
    {
        var remaining = db.Policies.Single();
        Require(remaining.Number == "DEMO-002" && remaining.PreviousRenewalDelays == 1,
            "Güncelleme veya silme yeni oturumda korunmadı.");
    }
    Console.WriteLine("Başarılı: ekleme, okuma, güncelleme, silme, doğrulama, kalıcılık ve yerel tahmin.");
}
finally
{
    Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
    directory.Delete(recursive: true);
}

Policy MakePolicy(string number, string name, int days, int delays, bool contacted)
{
    var policy = new Policy();
    policy.SetDetails(number, name, today.AddYears(-1), today.AddDays(days), delays, contacted);
    return policy;
}

static void Require(bool condition, string message)
{
    if (!condition) throw new InvalidOperationException(message);
}

static void Reject<T>(Action action) where T : Exception
{
    try { action(); }
    catch (T) { return; }
    throw new InvalidOperationException($"Beklenen hata oluşmadı: {typeof(T).Name}.");
}
