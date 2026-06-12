using accounting_software.Models.Domain;
using accounting_software.Services;
using Microsoft.AspNetCore.Mvc;

namespace accounting_software.Controllers;

public class LedgerController : Controller
{
    private readonly LedgerService _ledger;
    public LedgerController(LedgerService ledger) => _ledger = ledger;

    /// <summary>Chart of Accounts with current balances.</summary>
    public async Task<IActionResult> Index()
    {
        var rows = await _ledger.GetAccountBalancesAsync();
        return View(rows);
    }

    /// <summary>Detailed ledger (T-account) for one account with running balance.</summary>
    public async Task<IActionResult> Account(int id)
    {
        var vm = await _ledger.GetAccountLedgerAsync(id);
        if (vm is null) return NotFound();
        // Header (group) accounts are not posted to directly — send the user to the
        // Chart of Accounts rather than showing an empty ledger.
        if (vm.Account.IsHeader) return RedirectToAction(nameof(Index));
        return View(vm);
    }

    /// <summary>Trial Balance — all accounts with debit/credit columns that must tie out.</summary>
    public async Task<IActionResult> TrialBalance()
    {
        var rows = await _ledger.GetAccountBalancesAsync();
        return View(rows);
    }

    /// <summary>Balance Sheet — Assets = Liabilities + Equity at a point in time.</summary>
    public async Task<IActionResult> BalanceSheet()
    {
        var vm = await _ledger.GetBalanceSheetAsync();
        return View(vm);
    }

    /// <summary>Income Statement (P&amp;L) — Revenue − Expenses over a period.</summary>
    public async Task<IActionResult> IncomeStatement()
    {
        var vm = await _ledger.GetIncomeStatementAsync();
        return View(vm);
    }
}
