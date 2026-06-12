using accounting_software.Models.Domain;
using Microsoft.EntityFrameworkCore;

namespace accounting_software.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> JournalEntries => Set<JournalEntry>();
    public DbSet<JournalLine> JournalLines => Set<JournalLine>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<SalesInvoice> SalesInvoices => Set<SalesInvoice>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Account>(e =>
        {
            e.HasIndex(a => a.Code).IsUnique();
            e.HasOne(a => a.ParentAccount)
             .WithMany(a => a.Children)
             .HasForeignKey(a => a.ParentAccountId)
             .OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<JournalEntry>(e =>
        {
            e.HasIndex(j => j.Reference).IsUnique();
        });

        b.Entity<JournalLine>(e =>
        {
            e.Property(l => l.Debit).HasColumnType("decimal(18,2)");
            e.Property(l => l.Credit).HasColumnType("decimal(18,2)");
            e.HasOne(l => l.Account)
             .WithMany(a => a.JournalLines)
             .HasForeignKey(l => l.AccountId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(l => l.JournalEntry)
             .WithMany(j => j.Lines)
             .HasForeignKey(l => l.JournalEntryId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<SalesInvoice>(e =>
        {
            e.HasIndex(i => i.Number).IsUnique();
            e.Property(i => i.SubTotal).HasColumnType("decimal(18,2)");
            e.Property(i => i.TaxRate).HasColumnType("decimal(5,4)");
            e.Ignore(i => i.TaxAmount);
            e.Ignore(i => i.Total);
            e.HasOne(i => i.Customer)
             .WithMany(c => c.Invoices)
             .HasForeignKey(i => i.CustomerId)
             .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(i => i.JournalEntry)
             .WithMany()
             .HasForeignKey(i => i.JournalEntryId)
             .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
