using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;

namespace pool.Controllers;

public abstract class BaseController : Controller
{
    protected IActionResult ApiJson<T>(ApiResult<T> result) => Json(result);

    protected IActionResult ApiSuccess<T>(T data, string message = "", string title = "") =>
        ApiJson(ApiSuccessResult<T>.Create(data, title, message));

    protected IActionResult ApiFailed<T>(string message, string title = "خطا") =>
        ApiJson(ApiFailedResult<T>.Create(message, title));

    protected async Task<IActionResult> TryApiAsync<T>(Func<Task<ApiResult<T>>> action)
    {
        try
        {
            return ApiJson(await action());
        }
        catch (InvalidOperationException ex)
        {
            // Business/validation errors — safe to show the user
            return ApiFailed<T>(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            LogException(ex);
            return ApiFailed<T>(DbExceptionHelper.GetSaveErrorMessage(ex));
        }
        catch (Exception ex)
        {
            LogException(ex);
            var env = HttpContext.RequestServices.GetService<IWebHostEnvironment>();
            var message = env?.IsDevelopment() == true ? ex.Message : "خطا در سرور";
            return ApiFailed<T>(message);
        }
    }

    protected IActionResult TryView(Func<IActionResult> action)
    {
        try
        {
            return action();
        }
        catch (Exception ex)
        {
            LogException(ex);
            return RedirectToAction("Error", "Home");
        }
    }

    private void LogException(Exception ex)
    {
        var logger = HttpContext.RequestServices.GetService<ILoggerFactory>()
            ?.CreateLogger(GetType().Name);
        logger?.LogError(ex, "خطا در {Action}", RouteData.Values["action"]);
    }
}
