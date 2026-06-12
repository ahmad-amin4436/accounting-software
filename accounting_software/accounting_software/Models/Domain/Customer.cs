using System.ComponentModel.DataAnnotations;

namespace accounting_software.Models.Domain;

/// <summary>A customer (debtor) the business sells to on credit.</summary>
public class Customer
{
    public int Id { get; set; }

    [Required, MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(120)]
    public string? Email { get; set; }

    /// <summary>Default payment terms in days (e.g. 30 = Net 30).</summary>
    public int PaymentTermsDays { get; set; } = 30;

    public bool IsActive { get; set; } = true;

    public ICollection<SalesInvoice> Invoices { get; set; } = new List<SalesInvoice>();
}
