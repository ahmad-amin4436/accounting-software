using accounting_software.Models.Domain;

namespace accounting_software.Models.ViewModels;

/// <summary>A single line on a financial statement (one account or a subtotal).</summary>
public class StatementLine
{
    public string Code { get; set; } = string.Empty;
    public string Label { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    /// <summary>True for subtotal/total rows so the view can style them differently.</summary>
    public bool IsSubtotal { get; set; }
}

/// <summary>A named group of statement lines with a group total (e.g. "Current Assets").</summary>
public class StatementSection
{
    public string Title { get; set; } = string.Empty;
    public List<StatementLine> Lines { get; set; } = new();
    public decimal Total => Lines.Sum(l => l.Amount);
}

/// <summary>
/// Balance Sheet — a point-in-time snapshot. Current-year net profit is folded
/// into equity (retained earnings) so the accounting equation balances:
/// Assets = Liabilities + Equity.
/// </summary>
public class BalanceSheetViewModel
{
    public DateTime AsAt { get; set; }

    public StatementSection CurrentAssets { get; set; } = new() { Title = "Current Assets" };
    public StatementSection NonCurrentAssets { get; set; } = new() { Title = "Non-Current Assets" };
    public StatementSection CurrentLiabilities { get; set; } = new() { Title = "Current Liabilities" };
    public StatementSection NonCurrentLiabilities { get; set; } = new() { Title = "Non-Current Liabilities" };
    public StatementSection Equity { get; set; } = new() { Title = "Equity" };

    public decimal NetProfitForPeriod { get; set; }

    public decimal TotalAssets => CurrentAssets.Total + NonCurrentAssets.Total;
    public decimal TotalLiabilities => CurrentLiabilities.Total + NonCurrentLiabilities.Total;
    public decimal TotalEquity => Equity.Total;
    public decimal LiabilitiesAndEquity => TotalLiabilities + TotalEquity;

    /// <summary>The fundamental check: does A = L + E?</summary>
    public bool IsBalanced => Math.Round(TotalAssets, 2) == Math.Round(LiabilitiesAndEquity, 2);
}

/// <summary>
/// Income Statement (Profit &amp; Loss) — performance over a period.
/// Revenue − COGS = Gross Profit − Operating Expenses = Net Profit.
/// </summary>
public class IncomeStatementViewModel
{
    public DateTime PeriodStart { get; set; }
    public DateTime PeriodEnd { get; set; }

    public StatementSection Revenue { get; set; } = new() { Title = "Revenue" };
    public StatementSection CostOfSales { get; set; } = new() { Title = "Cost of Sales" };
    public StatementSection OperatingExpenses { get; set; } = new() { Title = "Operating Expenses" };

    public decimal TotalRevenue => Revenue.Total;
    public decimal TotalCogs => CostOfSales.Total;
    public decimal GrossProfit => TotalRevenue - TotalCogs;
    public decimal TotalOperatingExpenses => OperatingExpenses.Total;
    public decimal OperatingProfit => GrossProfit - TotalOperatingExpenses;
    public decimal NetProfit => OperatingProfit; // no tax/interest split in this demo

    public decimal GrossMargin => TotalRevenue == 0 ? 0 : GrossProfit / TotalRevenue;
    public decimal NetMargin => TotalRevenue == 0 ? 0 : NetProfit / TotalRevenue;
}
