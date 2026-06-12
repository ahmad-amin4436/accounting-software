using accounting_software.Models.Domain;
using accounting_software.Models.ViewModels;
using accounting_software.Services;
using Microsoft.AspNetCore.Mvc;

namespace accounting_software.Controllers;

/// <summary>
/// Sales / Accounts Receivable. Demonstrates the auto-journal rules engine:
/// posting a sales invoice automatically generates the balanced ledger entry.
/// </summary>
public class SalesController : Controller
{
    private readonly SalesInvoiceService _invoices;
    private readonly ILogger<SalesController> _logger;

    public SalesController(SalesInvoiceService invoices, ILogger<SalesController> logger)
    {
        _invoices = invoices;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
        => View(await _invoices.GetAllAsync());

    public async Task<IActionResult> Create()
    {
        var vm = new CreateInvoiceViewModel { Customers = await _invoices.GetCustomersAsync() };
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateInvoiceViewModel vm)
    {
        if (!ModelState.IsValid)
        {
            vm.Customers = await _invoices.GetCustomersAsync();
            return View(vm);
        }

        try
        {
            var invoice = await _invoices.CreateAndPostAsync(
                vm.CustomerId, vm.Date, vm.SubTotal, vm.TaxRate, vm.Description,
                User?.Identity?.Name ?? "demo.user");

            TempData["Posted"] = $"Invoice {invoice.Number} posted — a balanced journal entry was generated automatically.";
            return RedirectToAction(nameof(Details), new { id = invoice.Id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create invoice");
            ModelState.AddModelError(string.Empty, "Could not post the invoice: " + ex.Message);
            vm.Customers = await _invoices.GetCustomersAsync();
            return View(vm);
        }
    }

    public async Task<IActionResult> Details(int id)
    {
        var invoice = await _invoices.GetAsync(id);
        if (invoice is null) return NotFound();
        return View(invoice);
    }

    /// <summary>
    /// Live posting preview: given an amount + tax rate, returns the exact
    /// Dr/Cr lines the rules engine will generate — without saving anything.
    /// Used by the Create form to teach the double-entry impact in real time.
    /// </summary>
    [HttpGet]
    public IActionResult Preview(decimal subTotal, decimal taxRate)
    {
        var tax = Math.Round(subTotal * taxRate, 2);
        var total = subTotal + tax;
        var lines = new List<object>
        {
            new { account = "1100 · Accounts Receivable", debit = total, credit = 0m, side = "Dr" },
            new { account = "4010 · Sales Revenue", debit = 0m, credit = subTotal, side = "Cr" }
        };
        if (tax > 0)
            lines.Add(new { account = "2200 · Sales Tax Payable", debit = 0m, credit = tax, side = "Cr" });

        return Json(new
        {
            lines,
            totalDebit = total,
            totalCredit = total,
            balanced = true
        });
    }
}
