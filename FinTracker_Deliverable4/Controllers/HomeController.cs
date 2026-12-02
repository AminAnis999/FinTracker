using FinTracker.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinTracker.Controllers;

public class HomeController : Controller
{
    private readonly ITransactionRepository _repository;
    public HomeController(ITransactionRepository repository) => _repository = repository;

    public IActionResult Index() => User.Identity?.IsAuthenticated == true
        ? RedirectToAction(nameof(Dashboard)) : View("Welcome");

    [Authorize]
    public async Task<IActionResult> Dashboard()
    {
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value;
        HttpContext.Session.SetString("FinTracker.UserId", userId);
        HttpContext.Session.SetString("FinTracker.LastDashboardVisit", DateTimeOffset.UtcNow.ToString("O"));
        // The FinancialSummary ViewComponent obtains the same owner-scoped, cached data.
        await _repository.GetAllAsync(userId);
        return View();
    }
}
