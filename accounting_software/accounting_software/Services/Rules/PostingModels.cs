namespace accounting_software.Services.Rules;

/// <summary>
/// A semantic "account role" used by posting rules. Rules reference roles
/// (e.g. "Accounts Receivable") rather than hard-coded account ids, so the same
/// rule works regardless of how the Chart of Accounts is numbered. The role is
/// resolved to a concrete account by <see cref="AccountResolver"/>.
/// </summary>
public enum AccountRole
{
    Cash,
    Bank,
    AccountsReceivable,
    AccountsPayable,
    SalesRevenue,
    SalesTaxPayable,
    Inventory,
    CostOfGoodsSold,
    FixedAsset,
    AccumulatedDepreciation,
    DepreciationExpense,
    SalaryExpense,
    SalaryPayable,
    InventoryGainLoss
}

/// <summary>One intended leg of an auto-generated journal: debit or credit a role.</summary>
public sealed record PostingLine(AccountRole Role, decimal Debit, decimal Credit, string Description);

/// <summary>
/// A request to post a business event to the ledger. The rules engine turns this
/// into a balanced <c>JournalEntry</c>. The list of lines must already balance
/// (total debits == total credits) — the engine validates this before posting.
/// </summary>
public sealed class PostingRequest
{
    public required string SourceType { get; init; }      // e.g. "SalesInvoice"
    public required string SourceReference { get; init; } // e.g. "INV-1007"
    public required DateTime Date { get; init; }
    public required string Memo { get; init; }
    public string CreatedBy { get; init; } = "system";
    public List<PostingLine> Lines { get; init; } = new();

    public decimal TotalDebit => Lines.Sum(l => l.Debit);
    public decimal TotalCredit => Lines.Sum(l => l.Credit);
    public bool IsBalanced => TotalDebit == TotalCredit && TotalDebit > 0;
}
