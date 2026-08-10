using pool.Helper;
using pool.Services;

namespace pool.Middleware;

public class MembershipGateMiddleware
{
    private readonly RequestDelegate _next;

    public MembershipGateMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, CompanySubscriptionService subscriptionService)
    {
        if (context.User.Identity?.IsAuthenticated != true
            || AdminClaims.IsSuperAdmin(context.User))
        {
            await _next(context);
            return;
        }

        var companyId = context.User.GetCompanyId();
        if (companyId is null or <= 0)
        {
            await _next(context);
            return;
        }

        var controller = context.Request.RouteValues["controller"]?.ToString() ?? "";

        if (controller.Equals("Auth", StringComparison.OrdinalIgnoreCase)
            || controller.Equals("Subscription", StringComparison.OrdinalIgnoreCase)
            || controller.Equals("BotSetup", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        if (controller.Equals("Home", StringComparison.OrdinalIgnoreCase)
            && string.Equals(
                context.Request.RouteValues["action"]?.ToString(),
                "Error",
                StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        if (await subscriptionService.HasActiveMembershipAsync(companyId.Value))
        {
            await _next(context);
            return;
        }

        if (context.User.HasPermission(AppPermissions.ManageSubscription))
            context.Response.Redirect("/Subscription/Index");
        else
            context.Response.Redirect("/Subscription/StaffExpired");
    }
}
