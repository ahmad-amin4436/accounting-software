using accounting_software.Data;
using accounting_software.Models.Domain;
using accounting_software.Models.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace accounting_software.Services;

/// <summary>
/// Read-side analytics over the general ledger. Turns raw posted journal lines
/// into account balances, trial balances, financial statements and the KPIs the
/// executive dashboard renders.
/// </summary>
public class LedgerService
{
    private readonly AppDbContext _db;
    public LedgerService(AppDbContext db) => _db = db;

    /// <summary>Signed balance for a single account using its natural-balance side.</summary>
    private static decimal SignedBalance(NormalBalance nb, decimal debit, decimal credit)
        => nb == NormalBalance.Debit ? debit - credit : credit - debit;

    public async Task<List<AccountBalanceRow>> GetAccountBalancesAsync()
    {
        var accounts = await _db.Accounts
            .Include(a => a.ParentAccount)
            .OrderBy(a => a.Code)
            .ToListAsync();

        var sums = await _db.JournalLines
            .Where(l => l.JournalEntry.Status == JournalStatus.Posted)
            .GroupBy(l => l.AccountId)
            .Select(g => new { AccountId = g.Key, Debit = g.Sum(x => x.Debit), Credit = g.Sum(x => x.Credit) })
            .ToDictionaryAsync(x => x.AccountId);

        var rows = new List<AccountBalanceRow>();
        foreach (var a in accounts.Where(a => !a.IsHeader))
        {
            sums.TryGetValue(a.Id, out var s);
            var debit = s?.Debit ?? 0;
            var credit = s?.Credit ?? 0;
            rows.Add(new AccountBalanceRow
            {
                AccountId = a.Id,
                Code = a.Code,
                Name = a.Name,
                Type = a.Type,
                NormalBalance = a.NormalBalance,
                Group = a.ParentAccount?.Name ?? a.Type.ToString(),
                Debit = debit,
                Credit = credit,
                Balance = SignedBalance(a.NormalBalance, debit, credit)
            });
        }
        return rows;
    }

    public async Task<decimal> BalanceForTypeAsync(IEnumerable<AccountBalanceRow> rows, AccountType type)
        => await Task.FromResult(rows.Where(r => r.Type == type).Sum(r => r.Balance));

    public async Task<AccountLedgerViewModel?> GetAccountLedgerAsync(int accountId)
    {
        var account = await _db.Accounts.Include(a => a.ParentAccount)
            .FirstOrDefaultAsync(a => a.Id == accountId);
        if (account is null) return null;

        var lines = await _db.JournalLines
            .Include(l => l.JournalEntry)
            .Where(l => l.AccountId == accountId && l.JournalEntry.Status == JournalStatus.Posted)
            .OrderBy(l => l.JournalEntry.Date).ThenBy(l => l.Id)
            .ToListAsync();

        decimal running = 0;
        var entries = new List<LedgerEntryRow>();
        foreach (var l in lines)
        {
            running += SignedBalance(account.NormalBalance, l.Debit, l.Credit);
            entries.Add(new LedgerEntryRow
            {
                Date = l.JournalEntry.Date,
                Reference = l.JournalEntry.Reference,
                Memo = l.Description ?? l.JournalEntry.Memo,
                Debit = l.Debit,
                Credit = l.Credit,
                RunningBalance = running
            });
        }

        return new AccountLedgerViewModel
        {
            Account = account,
            Entries = entries,
            ClosingBalance = running
        };
    }

    public async Task<List<JournalEntry>> GetJournalEntriesAsync()
        => await _db.JournalEntries
            .Include(j => j.Lines).ThenInclude(l => l.Account)
            .OrderByDescending(j => j.Date).ThenByDescending(j => j.Id)
            .ToListAsync();

    public async Task<JournalEntry?> GetJournalEntryAsync(int id)
        => await _db.JournalEntries
            .Include(j => j.Lines).ThenInclude(l => l.Account)
            .FirstOrDefaultAsync(j => j.Id == id);

    /// <summary>Monthly revenue / expense / net-profit series for trend charts.</summary>
    public async Task<MonthlyTrend> GetMonthlyTrendAsync()
    {
        var lines = await _db.JournalLines
            .Include(l => l.Account)
            .Include(l => l.JournalEntry)
            .Where(l => l.JournalEntry.Status == JournalStatus.Posted &&
                        (l.Account.Type == AccountType.Revenue || l.Account.Type == AccountType.Expense))
            .ToListAsync();

        var grouped = lines
            .GroupBy(l => new { l.JournalEntry.Date.Year, l.JournalEntry.Date.Month })
            .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
            .ToList();

        var trend = new MonthlyTrend();
        foreach (var g in grouped)
        {
            var rev = g.Where(l => l.Account.Type == AccountType.Revenue).Sum(l => l.Credit - l.Debit);
            var exp = g.Where(l => l.Account.Type == AccountType.Expense).Sum(l => l.Debit - l.Credit);
            trend.Labels.Add(new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM"));
            trend.Revenue.Add(rev);
            trend.Expenses.Add(exp);
            trend.NetProfit.Add(rev - exp);
        }
        return trend;
    }

    /// <summary>Assembles the full executive dashboard view model.</summary>
    public async Task<DashboardViewModel> GetDashboardAsync()
    {
        var rows = await GetAccountBalancesAsync();
        var trend = await GetMonthlyTrendAsync();

        decimal Sum(AccountType t) => rows.Where(r => r.Type == t).Sum(r => r.Balance);
        decimal AccountBal(string code) => rows.FirstOrDefault(r => r.Code == code)?.Balance ?? 0;

        var revenue = Sum(AccountType.Revenue);
        var expenses = Sum(AccountType.Expense);
        var assets = Sum(AccountType.Asset);
        var liabilities = Sum(AccountType.Liability);
        var equity = Sum(AccountType.Equity);
        var netProfit = revenue - expenses;

        var cogs = AccountBal("5010");
        var grossProfit = revenue - cogs;
        var cash = AccountBal("1010") + AccountBal("1020");
        var receivables = AccountBal("1100");
        var payables = AccountBal("2010");
        var currentAssets = AccountBal("1010") + AccountBal("1020") + AccountBal("1100") + AccountBal("1200");
        var currentLiabilities = AccountBal("2010") + AccountBal("2200");

        return new DashboardViewModel
        {
            Revenue = revenue,
            GrossProfit = grossProfit,
            NetProfit = netProfit,
            Cash = cash,
            BankBalance = AccountBal("1020"),
            Receivables = receivables,
            Payables = payables,
            Expenses = expenses,
            Assets = assets,
            Liabilities = liabilities,
            Equity = equity + netProfit, // earnings flow to equity
            Trend = trend,
            WorkingCapital = currentAssets - currentLiabilities,
            CurrentRatio = currentLiabilities == 0 ? 0 : currentAssets / currentLiabilities,
            DebtRatio = assets == 0 ? 0 : liabilities / assets,
            ProfitMargin = revenue == 0 ? 0 : netProfit / revenue,
            GrossMargin = revenue == 0 ? 0 : grossProfit / revenue,
            // A simple composite 0–100 health score from margin, liquidity and leverage.
            HealthScore = ComputeHealthScore(
                netProfit / Math.Max(revenue, 1),
                currentLiabilities == 0 ? 3 : currentAssets / currentLiabilities,
                assets == 0 ? 1 : liabilities / assets)
        };
    }

    /// <summary>
    /// Builds the Balance Sheet from posted balances. Accounts are split into
    /// current vs non-current by code range, and current-year net profit is added
    /// to equity as retained earnings so the statement balances.
    /// </summary>
    public async Task<BalanceSheetViewModel> GetBalanceSheetAsync()
    {
        var rows = await GetAccountBalancesAsync();
        var vm = new BalanceSheetViewModel { AsAt = DateTime.Now };

        // Non-current assets are coded 1500+ in our chart of accounts; everything
        // else under Assets is treated as current.
        foreach (var r in rows.Where(r => r.Type == AccountType.Asset).OrderBy(r => r.Code))
        {
            var section = IsNonCurrent(r.Code) ? vm.NonCurrentAssets : vm.CurrentAssets;
            section.Lines.Add(Line(r));
        }

        // Long-term debt (loans, code 2500+) is non-current; payables/tax are current.
        foreach (var r in rows.Where(r => r.Type == AccountType.Liability).OrderBy(r => r.Code))
        {
            var section = IsNonCurrent(r.Code) ? vm.NonCurrentLiabilities : vm.CurrentLiabilities;
            section.Lines.Add(Line(r));
        }

        foreach (var r in rows.Where(r => r.Type == AccountType.Equity).OrderBy(r => r.Code))
            vm.Equity.Lines.Add(Line(r));

        // Fold current-period profit into equity (current-year retained earnings).
        var revenue = rows.Where(r => r.Type == AccountType.Revenue).Sum(r => r.Balance);
        var expenses = rows.Where(r => r.Type == AccountType.Expense).Sum(r => r.Balance);
        vm.NetProfitForPeriod = revenue - expenses;
        vm.Equity.Lines.Add(new StatementLine
        {
            Code = "—",
            Label = "Current Year Earnings",
            Amount = vm.NetProfitForPeriod
        });

        return vm;
    }

    /// <summary>Builds the Income Statement (P&amp;L) for the period covered by the ledger.</summary>
    public async Task<IncomeStatementViewModel> GetIncomeStatementAsync()
    {
        var rows = await GetAccountBalancesAsync();
        var dates = await _db.JournalEntries
            .Where(j => j.Status == JournalStatus.Posted)
            .Select(j => j.Date)
            .ToListAsync();

        var vm = new IncomeStatementViewModel
        {
            PeriodStart = dates.Count > 0 ? dates.Min() : DateTime.Now,
            PeriodEnd = dates.Count > 0 ? dates.Max() : DateTime.Now
        };

        foreach (var r in rows.Where(r => r.Type == AccountType.Revenue).OrderBy(r => r.Code))
            vm.Revenue.Lines.Add(Line(r));

        // Cost of Goods Sold (code 5010) is separated from other operating expenses
        // so we can show gross profit.
        foreach (var r in rows.Where(r => r.Type == AccountType.Expense).OrderBy(r => r.Code))
        {
            var section = r.Code == "5010" ? vm.CostOfSales : vm.OperatingExpenses;
            section.Lines.Add(Line(r));
        }

        return vm;
    }

    private static bool IsNonCurrent(string code)
    {
        // Asset codes >= 1500 (e.g. Equipment) and liability codes >= 2500 (e.g. loans).
        if (!int.TryParse(code, out var n)) return false;
        return (n is >= 1500 and < 2000) || (n >= 2500 && n < 3000);
    }

    private static StatementLine Line(AccountBalanceRow r) => new()
    {
        Code = r.Code,
        Label = r.Name,
        Amount = r.Balance
    };

    private static int ComputeHealthScore(decimal margin, decimal currentRatio, decimal debtRatio)
    {
        // Margin up to 40 pts, liquidity up to 35 pts, low leverage up to 25 pts.
        var marginPts = Math.Clamp(margin / 0.25m, 0, 1) * 40;
        var liquidityPts = Math.Clamp((currentRatio - 1m) / 1.5m, 0, 1) * 35;
        var leveragePts = Math.Clamp((1m - debtRatio) / 0.7m, 0, 1) * 25;
        return (int)Math.Round(marginPts + liquidityPts + leveragePts);
    }
}
