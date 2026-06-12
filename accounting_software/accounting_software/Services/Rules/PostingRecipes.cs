using accounting_software.Models.Domain;

namespace accounting_software.Services.Rules;

/// <summary>
/// The "recipe book" for automatic journal generation. Each method encodes the
/// standard double-entry pattern for a business document type, exactly as listed
/// in the spec's Automatic Journal Generation table. Keeping the recipes here
/// (separate from persistence) keeps the accounting logic testable and explicit.
/// </summary>
public static class PostingRecipes
{
    /// <summary>
    /// Sales Invoice:
    ///   Dr Accounts Receivable (total incl. tax)
    ///       Cr Sales Revenue (net)
    ///       Cr Sales Tax Payable (tax)
    /// </summary>
    public static PostingRequest ForSalesInvoice(SalesInvoice inv)
    {
        var req = new PostingRequest
        {
            SourceType = nameof(SalesInvoice),
            SourceReference = inv.Number,
            Date = inv.Date,
            Memo = $"Sales invoice {inv.Number} — {inv.Customer?.Name ?? "customer"}",
            CreatedBy = "sales.module"
        };

        req.Lines.Add(new PostingLine(AccountRole.AccountsReceivable, inv.Total, 0,
            $"Amount due from {inv.Customer?.Name}"));
        req.Lines.Add(new PostingLine(AccountRole.SalesRevenue, 0, inv.SubTotal,
            "Revenue earned"));
        if (inv.TaxAmount > 0)
            req.Lines.Add(new PostingLine(AccountRole.SalesTaxPayable, 0, inv.TaxAmount,
                $"Sales tax collected ({inv.TaxRate:P0})"));

        return req;
    }

    // Additional recipes (customer payment, purchase invoice, vendor payment,
    // payroll, asset purchase, depreciation, inventory adjustment) follow the
    // same shape and can be added here as those modules are built.
}
