using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace PoliSense.Core;

public sealed class Policy
{
    public int Id { get; private set; }
    public string Number { get; private set; } = "";
    public string CustomerName { get; private set; } = "";
    public DateOnly StartsOn { get; private set; }
    public DateOnly ExpiresOn { get; private set; }
    public int PreviousRenewalDelays { get; private set; }
    public bool Contacted { get; private set; }

    public void SetDetails(string number, string customerName, DateOnly startsOn, DateOnly expiresOn,
        int previousRenewalDelays, bool contacted)
    {
        number = number.Trim().ToUpperInvariant();
        customerName = customerName.Trim();
        if (number.Length is < 1 or > 40 || customerName.Length is < 1 or > 100)
            throw new ArgumentException("Poliçe numarası 1–40, müşteri adı 1–100 karakter olmalı.");
        if (expiresOn <= startsOn)
            throw new ArgumentException("Bitiş tarihi başlangıçtan sonra olmalı.");
        if (previousRenewalDelays is < 0 or > 20)
            throw new ArgumentOutOfRangeException(nameof(previousRenewalDelays), "Gecikme sayısı 0–20 olmalı.");
        Number = number;
        CustomerName = customerName;
        StartsOn = startsOn;
        ExpiresOn = expiresOn;
        PreviousRenewalDelays = previousRenewalDelays;
        Contacted = contacted;
    }
}

public sealed class PolicyContext(string databasePath) : DbContext
{
    public DbSet<Policy> Policies => Set<Policy>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        var connection = new SqliteConnectionStringBuilder { DataSource = databasePath };
        options.UseSqlite(connection.ConnectionString);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<Policy>().HasIndex(p => p.Number).IsUnique();
    }
}
