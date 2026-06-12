namespace accounting_software.Models.Domain;

/// <summary>
/// The five fundamental accounting element types. Every account in the Chart of
/// Accounts rolls up into exactly one of these. They drive the accounting
/// equation: Assets = Liabilities + Equity, and the income statement
/// (Revenue - Expenses = Net Profit).
/// </summary>
public enum AccountType
{
    Asset = 1,
    Liability = 2,
    Equity = 3,
    Revenue = 4,
    Expense = 5
}

/// <summary>
/// The "natural balance" side of an account. Assets and Expenses normally carry
/// a debit balance; Liabilities, Equity and Revenue normally carry a credit
/// balance. Used to compute signed balances and to teach debit/credit rules.
/// </summary>
public enum NormalBalance
{
    Debit = 1,
    Credit = 2
}

/// <summary>Lifecycle of a journal entry as it moves through the approval workflow.</summary>
public enum JournalStatus
{
    Draft = 0,
    PendingReview = 1,
    Approved = 2,
    Posted = 3,
    Reversed = 4
}
