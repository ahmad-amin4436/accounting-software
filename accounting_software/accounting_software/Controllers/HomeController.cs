using System.Diagnostics;
using accounting_software.Models;
using Microsoft.AspNetCore.Mvc;

namespace accounting_software.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        // The dashboard is the application home; send legacy "/Home" traffic there.
        public IActionResult Index() => RedirectToAction("Index", "Dashboard");

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
