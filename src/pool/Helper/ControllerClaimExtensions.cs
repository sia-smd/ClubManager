using Microsoft.AspNetCore.Mvc;

namespace pool.Helper;

public static class ControllerClaimExtensions
{
    public static int? GetUserId(this ControllerBase controller) =>
        controller.User.GetUserId();

    public static int? GetCompanyId(this ControllerBase controller) =>
        controller.User.GetCompanyId();

    public static int RequireCompanyId(this ControllerBase controller) =>
        controller.GetCompanyId()
        ?? throw new InvalidOperationException("شناسه شرکت در نشست کاربر یافت نشد");

    public static int RequireUserId(this ControllerBase controller) =>
        controller.GetUserId()
        ?? throw new InvalidOperationException("شناسه کاربر در نشست یافت نشد");
}
