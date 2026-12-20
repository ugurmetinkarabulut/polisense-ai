using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace PoliSense.Core;

public record CustomerRow(int Id, string FullName);
public record PolicyDraft(int CustomerId, string Number, PolicyKind Kind, DateOnly StartsOn,
    DateOnly ExpiresOn, int PreviousRenewalDelays, bool Contacted);
public record PolicyRow(int Id, int CustomerId, string CustomerName, string Number, PolicyKind Kind,
    DateOnly StartsOn, DateOnly ExpiresOn, int PreviousRenewalDelays, bool Contacted);

public sealed class PolicyBook(string databasePath)
{
    public void Initialize()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(databasePath))!);
        using var db = Open();
        db.Database.EnsureCreated();
        // İlk CLI demosu kalıcı veri üretmiyordu. Eski şema verilirse üzerine yazma.
        try { _ = db.Customers.Any(); }
        catch (SqliteException ex) when (ex.SqliteErrorCode == 1)
        { throw new InvalidOperationException("Bu dosya uyumlu PoliSense veritabanı değil. Mevcut dosya değiştirilmedi.", ex); }
    }

    public IReadOnlyList<CustomerRow> Customers()
    {
        using var db = Open();
        return db.Customers.AsNoTracking().OrderBy(c => c.FullName).ThenBy(c => c.Id)
            .Select(c => new CustomerRow(c.Id, c.FullName)).ToList();
    }

    public int SaveCustomer(string fullName, int? id = null)
    {
        using var db = Open();
        Customer customer;
        if (id.HasValue)
        {
            customer = db.Customers.Find(id.Value) ?? throw Missing("Müşteri");
        }
        else
        {
            customer = new Customer();
        }

        customer.Rename(fullName);
        if (!id.HasValue)
            db.Customers.Add(customer);

        db.SaveChanges();
        return customer.Id;
    }

    public void DeleteCustomer(int id)
    {
        using var db = Open();
        var customer = db.Customers.Find(id) ?? throw Missing("Müşteri");
        if (db.Policies.Any(p => p.CustomerId == id))
            throw new InvalidOperationException("Poliçesi olan müşteri silinemez. Önce poliçelerini düzenleyin.");
        db.Customers.Remove(customer);
        db.SaveChanges();
    }

    public int SavePolicy(PolicyDraft draft, int? id = null)
    {
        using var db = Open();
        Policy policy;
        if (id.HasValue)
        {
            policy = db.Policies.Find(id.Value) ?? throw Missing("Poliçe");
        }
        else
        {
            policy = new Policy();
        }

        policy.SetDetails(draft);
        var customerExists = db.Customers.Any(c => c.Id == draft.CustomerId);
        if (!customerExists)
            throw Missing("Müşteri");

        // Düzenlemede poliçenin kendi numarası başka bir kayıt sayılmaz.
        var numberAlreadyUsed = db.Policies.Any(p => p.Number == policy.Number && p.Id != policy.Id);
        if (numberAlreadyUsed)
            throw new InvalidOperationException("Bu poliçe numarası zaten kayıtlı.");

        if (!id.HasValue)
            db.Policies.Add(policy);

        db.SaveChanges();
        return policy.Id;
    }

    public void DeletePolicy(int id)
    {
        using var db = Open();
        db.Policies.Remove(db.Policies.Find(id) ?? throw Missing("Poliçe"));
        db.SaveChanges();
    }

    public IReadOnlyList<PolicyRow> Policies(int? customerId = null)
    {
        using var db = Open();
        var query = db.Policies.AsNoTracking();
        if (customerId is int id) query = query.Where(p => p.CustomerId == id);
        return Rows(query);
    }

    public IReadOnlyList<PolicyRow> Upcoming(DateOnly today, int days)
    {
        if (days is not (7 or 14 or 30)) throw new ArgumentException("7, 14 veya 30 gün seçin.");
        var lastDay = today.AddDays(days);
        using var db = Open();
        // Bugün ve son gün dahil. Bu listeyi model değil, tarih filtresi üretir.
        var upcomingPolicies = db.Policies.AsNoTracking()
            .Where(policy => policy.ExpiresOn >= today && policy.ExpiresOn <= lastDay);
        return Rows(upcomingPolicies);
    }

    public IReadOnlyList<PolicyRow> Expired(DateOnly today)
    {
        using var db = Open();
        return Rows(db.Policies.AsNoTracking().Where(p => p.ExpiresOn < today));
    }

    private static List<PolicyRow> Rows(IQueryable<Policy> query) =>
        query.OrderBy(p => p.ExpiresOn).ThenBy(p => p.Id)
            .Select(p => new PolicyRow(p.Id, p.CustomerId, p.Customer.FullName, p.Number, p.Kind,
                p.StartsOn, p.ExpiresOn, p.PreviousRenewalDelays, p.Contacted)).ToList();

    private PolicyContext Open() => new(databasePath);
    private static KeyNotFoundException Missing(string entity) => new($"{entity} bulunamadı.");
}
