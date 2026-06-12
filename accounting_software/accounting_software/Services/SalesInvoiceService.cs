using accounting_software.Data;
using accounting_software.Models.Domain;
using accounting_software.Services.Rules;
using Microsoft.EntityFrameworkCore;

namespace accounting_software.Services;

/// <summary>
/// Application service for sales invoices. Creating-and-posting an invoice runs
/// it through the accounting rules engine, which generates the balanced journal
/// (Dr AR / Cr Revenue / Cr Tax) and links it back to the invoice.
/// </summary>
public class SalesInvoiceService
{
    private readonly AppDbContext _db;
    private readonly AutoJournalService _autoJournal;
    private readonly ILogger<SalesInvoiceService> _logger;

    public SalesInvoiceService(AppDbContext db, AutoJournalService autoJournal, ILogger<SalesInvoiceService> logger)
    {
        _db = db;
        _autoJournal = autoJournal;
        _logger = logger;
    }

    public async Task<List<SalesInvoice>> GetAllAsync()
        => await _db.SalesInvoices
            .Include(i => i.Customer)
            .Include(i => i.JournalEntry)
            .OrderByDescending(i => i.Date).ThenByDescending(i => i.Id)
            .ToListAsync();

    public async Task<SalesInvoice?> GetAsync(int id)
        => await _db.SalesInvoices
            .Include(i => i.Customer)
            .Include(i => i.JournalEntry).ThenInclude(j => j!.Lines).ThenInclude(l => l.Account)
            .FirstOrDefaultAsync(i => i.Id == id);

    public async Task<List<Customer>> GetCustomersAsync()
        => await _db.Customers.Where(c => c.IsActive).OrderBy(c => c.Name).ToListAsync();

    /// <summary>
    /// Creates a sales invoice and immediately posts the auto-generated journal.
    /// Runs in a transaction so the invoice and its journal commit together.
    /// </summary>
    public async Task<SalesInvoice> CreateAndPostAsync(int customerId, DateTime date, decimal subTotal,
        decimal taxRate, string? description, string createdBy)
    {
        var customer = await _db.Customers.FindAsync(customerId)
            ?? throw new InvalidOperationException($"Customer {customerId} not found.");

        var invoice = new SalesInvoice
        {
            Number = await NextNumberAsync(),
            CustomerId = customerId,
            Customer = customer,
            Date = date,
            DueDate = date.AddDays(customer.PaymentTermsDays),
            SubTotal = subTotal,
            TaxRate = taxRate,
            Description = description,
            Status = InvoiceStatus.Draft,
            CreatedAtUtc = DateTime.UtcNow
        };

        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            _db.SalesInvoices.Add(invoice);
            await _db.SaveChangesAsync();

            // Generate + post the balanced journal via the rules engine.
            var request = PostingRecipes.ForSalesInvoice(invoice);
            var journal = await _autoJournal.PostAsync(request);

            invoice.JournalEntryId = journal.Id;
            invoice.Status = InvoiceStatus.Posted;
            await _db.SaveChangesAsync();

            await tx.CommitAsync();
            _logger.LogInformation("Invoice {Number} created and posted as {Ref}", invoice.Number, journal.Reference);
            return invoice;
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    private async Task<string> NextNumberAsync()
    {
        const string prefix = "INV-";
        var numbers = await _db.SalesInvoices
            .Where(i => i.Number.StartsWith(prefix))
            .Select(i => i.Number)
            .ToListAsync();

        var max = numbers
            .Select(n => int.TryParse(n[prefix.Length..], out var v) ? v : 0)
            .DefaultIfEmpty(1000)
            .Max();

        return $"{prefix}{max + 1}";
    }
}
