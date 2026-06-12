using accounting_software.Services;
using Microsoft.AspNetCore.Mvc;

namespace accounting_software.Controllers;

public class DashboardController : Controller
{
    private readonly LedgerService _ledger;
    public DashboardController(LedgerService ledger) => _ledger = ledger;

    public async Task<IActionResult> Index()
    {
        var vm = await _ledger.GetDashboardAsync();
        return View(vm);
    }
}
