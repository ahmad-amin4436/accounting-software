using System.ComponentModel.DataAnnotations;
using accounting_software.Models.Domain;

namespace accounting_software.Models.ViewModels;

/// <summary>Form model for creating a sales invoice.</summary>
public class CreateInvoiceViewModel
{
    [Required(ErrorMessage = "Please choose a customer.")]
    [Display(Name = "Customer")]
    public int CustomerId { get; set; }

    [Display(Name = "Invoice Date")]
    [DataType(DataType.Date)]
    public DateTime Date { get; set; } = DateTime.Today;

    [Required]
    [Range(0.01, 100_000_000, ErrorMessage = "Amount must be greater than zero.")]
    [Display(Name = "Amount (before tax)")]
    public decimal SubTotal { get; set; }

    [Range(0, 1, ErrorMessage = "Tax rate must be between 0 and 1.")]
    [Display(Name = "Tax Rate")]
    public decimal TaxRate { get; set; } = 0.10m;

    [MaxLength(250)]
    public string? Description { get; set; }

    public List<Customer> Customers { get; set; } = new();
}
