using accounting_software.Services;
using Microsoft.AspNetCore.Mvc;

namespace accounting_software.Controllers;

public class JournalController : Controller
{
    private readonly LedgerService _ledger;
    public JournalController(LedgerService ledger) => _ledger = ledger;

    public async Task<IActionResult> Index()
    {
        var entries = await _ledger.GetJournalEntriesAsync();
        return View(entries);
    }

    public async Task<IActionResult> Details(int id)
    {
        var entry = await _ledger.GetJournalEntryAsync(id);
        if (entry is null) return NotFound();
        return View(entry);
    }
}
