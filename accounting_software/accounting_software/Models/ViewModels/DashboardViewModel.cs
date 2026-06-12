using accounting_software.Models.Domain;

namespace accounting_software.Models.ViewModels;

public class DashboardViewModel
{
    public decimal Revenue { get; set; }
    public decimal GrossProfit { get; set; }
    public decimal NetProfit { get; set; }
    public decimal Cash { get; set; }
    public decimal BankBalance { get; set; }
    public decimal Receivables { get; set; }
    public decimal Payables { get; set; }
    public decimal Expenses { get; set; }
    public decimal Assets { get; set; }
    public decimal Liabilities { get; set; }
    public decimal Equity { get; set; }

    public decimal WorkingCapital { get; set; }
    public decimal CurrentRatio { get; set; }
    public decimal DebtRatio { get; set; }
    public decimal ProfitMargin { get; set; }
    public decimal GrossMargin { get; set; }
    public int HealthScore { get; set; }

    public MonthlyTrend Trend { get; set; } = new();
}

public class MonthlyTrend
{
    public List<string> Labels { get; set; } = new();
    public List<decimal> Revenue { get; set; } = new();
    public List<decimal> Expenses { get; set; } = new();
    public List<decimal> NetProfit { get; set; } = new();
}

public class AccountBalanceRow
{
    public int AccountId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Group { get; set; } = string.Empty;
    public AccountType Type { get; set; }
    public NormalBalance NormalBalance { get; set; }
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public decimal Balance { get; set; }
}

public class AccountLedgerViewModel
{
    public Account Account { get; set; } = null!;
    public List<LedgerEntryRow> Entries { get; set; } = new();
    public decimal ClosingBalance { get; set; }
}

public class LedgerEntryRow
{
    public DateTime Date { get; set; }
    public string Reference { get; set; } = string.Empty;
    public string Memo { get; set; } = string.Empty;
    public decimal Debit { get; set; }
    public decimal Credit { get; set; }
    public decimal RunningBalance { get; set; }
}
