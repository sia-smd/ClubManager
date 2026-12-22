using Microsoft.AspNetCore.Mvc;
using pool.Services;

namespace pool.ViewComponents;

public class BotStatusBannerViewComponent : ViewComponent
{
    private readonly CompanySubscriptionAccessor _subscription;

    public BotStatusBannerViewComponent(CompanySubscriptionAccessor subscription)
    {
        _subscription = subscription;
    }

    public IViewComponentResult Invoke()
    {
        var hasBot = _subscription.HasBot;
        var registered = _subscription.HasBotRegistered;
        var controller = ViewContext.RouteData.Values["controller"]?.ToString();
        return View((hasBot, registered, controller));
    }
}
