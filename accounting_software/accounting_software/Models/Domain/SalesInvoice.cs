using System.ComponentModel.DataAnnotations;

namespace accounting_software.Models.Domain;

public enum InvoiceStatus
{
    Draft = 0,
    Posted = 1,   // a journal has been generated and posted to the ledger
    Paid = 2,
    Cancelled = 3
}

/// <summary>
/// A sales invoice. When posted, the accounting rules engine automatically
/// generates a balanced journal entry (Dr Accounts Receivable / Cr Revenue +
/// Cr Sales Tax Payable) and links it back to this invoice.
/// </summary>
public class SalesInvoice
{
    public int Id { get; set; }

    [Required, MaxLength(30)]
    public string Number { get; set; } = string.Empty;

    public int CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;

    public DateTime Date { get; set; }
    public DateTime DueDate { get; set; }

    [MaxLength(250)]
    public string? Description { get; set; }

    /// <summary>Net amount before tax.</summary>
    public decimal SubTotal { get; set; }

    /// <summary>Tax rate applied (e.g. 0.10 for 10%).</summary>
    public decimal TaxRate { get; set; } = 0.10m;

    public decimal TaxAmount => Math.Round(SubTotal * TaxRate, 2);
    public decimal Total => SubTotal + TaxAmount;

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    /// <summary>The auto-generated journal entry, once posted.</summary>
    public int? JournalEntryId { get; set; }
    public JournalEntry? JournalEntry { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
