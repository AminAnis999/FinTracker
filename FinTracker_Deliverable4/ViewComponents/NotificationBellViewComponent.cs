using Microsoft.AspNetCore.Mvc;

namespace FinTracker.ViewComponents;

public class NotificationBellViewComponent : ViewComponent
{
    public IViewComponentResult Invoke() => View();
}
