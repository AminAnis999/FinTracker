using FinTracker.Models;
using FinTracker.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace FinTracker.ViewComponents;

public class FinancialSummaryViewComponent : ViewComponent
{
    private readonly ITransactionRepository _repository;
    public FinancialSummaryViewComponent(ITransactionRepository repository) => _repository = repository;

    public async Task<IViewComponentResult> InvokeAsync(string userId)
    {
        var transactions = await _repository.GetAllAsync(userId);
        var model = new DashboardViewModel
        {
            TotalIncome = transactions.Where(x => x.Type == "Income").Sum(x => x.Amount),
            TotalExpenses = transactions.Where(x => x.Type == "Expense").Sum(x => x.Amount),
            RecentTransactions = transactions.Take(6).ToList()
        };
        return View(model);
    }
}
