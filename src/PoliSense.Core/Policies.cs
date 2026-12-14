using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace PoliSense.Core;

public enum PolicyKind { Trafik = 1, Kasko, Konut, Saglik, Diger }

public sealed class Customer
{
    public int Id { get; private set; }
    public string FullName { get; private set; } = "";

    internal void Rename(string fullName)
    {
        fullName = fullName.Trim();
        if (fullName.Length is < 2 or > 100)
            throw new ArgumentException("Müşteri adı 2–100 karakter olmalı.");
        FullName = fullName;
    }
}

public sealed class Policy
{
    public int Id { get; private set; }
    public int CustomerId { get; private set; }
    public Customer Customer { get; private set; } = null!;
    public string Number { get; private set; } = "";
    public PolicyKind Kind { get; private set; }
    public DateOnly StartsOn { get; private set; }
    public DateOnly ExpiresOn { get; private set; }
    public int PreviousRenewalDelays { get; private set; }
    public bool Contacted { get; private set; }

    internal static string NormalizeNumber(string number) => number.Trim().ToUpperInvariant();

    internal void SetDetails(PolicyDraft draft)
    {
        var number = NormalizeNumber(draft.Number);
        if (number.Length is < 1 or > 40)
            throw new ArgumentException("Poliçe numarası 1–40 karakter olmalı.");
        if (!Enum.IsDefined(draft.Kind))
            throw new ArgumentException("Geçerli bir poliçe türü seçin.");
        if (draft.ExpiresOn <= draft.StartsOn)
            throw new ArgumentException("Bitiş tarihi başlangıçtan sonra olmalı.");
        if (draft.PreviousRenewalDelays is < 0 or > 20)
            throw new ArgumentException("Gecikme sayısı 0–20 olmalı.");
        CustomerId = draft.CustomerId;
        Number = number;
        Kind = draft.Kind;
        StartsOn = draft.StartsOn;
        ExpiresOn = draft.ExpiresOn;
        PreviousRenewalDelays = draft.PreviousRenewalDelays;
        Contacted = draft.Contacted;
    }
}

internal sealed class PolicyContext(string databasePath) : DbContext
{
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Policy> Policies => Set<Policy>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var connection = new SqliteConnectionStringBuilder { DataSource = databasePath, ForeignKeys = true };
        options.UseSqlite(connection.ConnectionString);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Policy>().HasIndex(p => p.Number).IsUnique();
        builder.Entity<Policy>().HasIndex(p => p.ExpiresOn);
        builder.Entity<Policy>().HasOne(p => p.Customer).WithMany()
            .HasForeignKey(p => p.CustomerId).OnDelete(DeleteBehavior.Restrict);
    }
}
