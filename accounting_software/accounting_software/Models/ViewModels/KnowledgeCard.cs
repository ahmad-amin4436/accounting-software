namespace accounting_software.Models.ViewModels;

/// <summary>
/// The 5-part Accounting Knowledge Layer attached to every transaction screen,
/// turning the ERP into a learning platform for non-accountants.
/// </summary>
public class KnowledgeCard
{
    public string Topic { get; set; } = string.Empty;

    /// <summary>What Is This? — the accounting concept in plain language.</summary>
    public string WhatIsThis { get; set; } = string.Empty;

    /// <summary>Why Is It Needed? — the business importance.</summary>
    public string WhyNeeded { get; set; } = string.Empty;

    /// <summary>Accounting Impact — accounts affected, ledger + report changes.</summary>
    public List<string> AccountsAffected { get; set; } = new();
    public string LedgerChange { get; set; } = string.Empty;
    public string ReportsChanged { get; set; } = string.Empty;

    /// <summary>Example Transaction — a concrete worked example.</summary>
    public string ExampleNarrative { get; set; } = string.Empty;
    public List<ExampleLine> ExampleEntry { get; set; } = new();

    /// <summary>Best Practice — accountant recommendations.</summary>
    public string BestPractice { get; set; } = string.Empty;

    public record ExampleLine(string Account, decimal Debit, decimal Credit);
}

/// <summary>Static catalog of knowledge cards keyed by topic.</summary>
public static class KnowledgeCatalog
{
    public static KnowledgeCard SalesInvoice() => new()
    {
        Topic = "Sales Invoice",
        WhatIsThis =
            "A sales invoice is a document you send a customer to request payment for goods or services delivered on credit. " +
            "In accounting terms, it records that you have earned revenue and that the customer now owes you money.",
        WhyNeeded =
            "It's the legal record of a sale, the basis for collecting payment, and the trigger that recognizes revenue in the correct period. " +
            "Without it, sales would be invisible to your financial statements until cash arrived — which can be weeks later.",
        AccountsAffected = new()
        {
            "Accounts Receivable (Asset) — increases by the total owed",
            "Sales Revenue (Income) — increases by the net amount",
            "Sales Tax Payable (Liability) — increases by the tax collected on behalf of the tax authority"
        },
        LedgerChange =
            "A balanced journal entry is posted: Accounts Receivable is debited, while Sales Revenue and Sales Tax Payable are credited.",
        ReportsChanged =
            "Income Statement (revenue rises), Balance Sheet (receivables and tax liability rise), Trial Balance, and the AR Aging report.",
        ExampleNarrative =
            "You sell $1,000 of consulting to Acme Industries plus 10% sales tax. Acme will pay in 30 days.",
        ExampleEntry = new()
        {
            new("Accounts Receivable", 1_100m, 0),
            new("Sales Revenue", 0, 1_000m),
            new("Sales Tax Payable", 0, 100m)
        },
        BestPractice =
            "Invoice promptly — revenue recognition and collection both start the day you invoice. " +
            "Always separate the tax line from revenue (the tax isn't yours; you're holding it for the government), " +
            "and set clear due dates so your AR aging stays accurate."
    };
}
