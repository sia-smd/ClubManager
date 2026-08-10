using System.Linq;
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
        ApiJson(ApiFailedResult<T>.Create(SanitizeUserMessage(message), title));

    protected async Task<IActionResult> TryApiAsync<T>(Func<Task<ApiResult<T>>> action)
    {
        try
        {
            return ApiJson(await action());
        }
        catch (UserFacingException ex)
        {
            return ApiFailed<T>(ex.Message);
        }
        catch (ExternalServiceException ex)
        {
            LogException(ex);
            return ApiFailed<T>(ex.UserMessage);
        }
        catch (InvalidOperationException ex)
        {
            // پیام‌های کسب‌وکاری فارسی؛ اگر فنی به نظر برسد لاگ و پیام عمومی
            if (IsTechnicalMessage(ex.Message))
            {
                LogException(ex);
                return ApiFailed<T>(UserErrorMessages.Generic);
            }

            return ApiFailed<T>(ex.Message);
        }
        catch (DbUpdateException ex)
        {
            LogException(ex);
            return ApiFailed<T>(DbExceptionHelper.GetSaveErrorMessage(ex));
        }
        catch (HttpRequestException ex)
        {
            LogException(ex);
            return ApiFailed<T>(UserErrorMessages.Network);
        }
        catch (TaskCanceledException ex)
        {
            LogException(ex);
            return ApiFailed<T>(UserErrorMessages.Network);
        }
        catch (Exception ex)
        {
            LogException(ex);
            // هرگز متن خام Exception را به کلاینت برنگردان (حتی در Development)
            return ApiFailed<T>(UserErrorMessages.Generic);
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

    internal static bool IsTechnicalMessage(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return true;

        var m = message.ToLowerInvariant();
        var hasPersian = message.Any(c => c is >= '\u0600' and <= '\u06FF');
        var looksLikeStack =
            m.Contains("exception")
            || m.Contains("stack trace")
            || m.Contains("hresult")
            || m.Contains("sqlclient")
            || m.Contains("entity framework")
            || m.Contains("system.")
            || m.Contains(" at ");

        // پیام‌های فارسی کسب‌وکاری را به‌خاطر نام سرویس انگلیسی سانسور نکن
        if (hasPersian && !looksLikeStack && !message.Contains("://"))
            return false;

        return m.Contains("localhost")
               || m.Contains("127.0.0.1")
               || m.Contains("connection")
               || m.Contains("refused")
               || m.Contains("timeout")
               || m.Contains("socket")
               || m.Contains("httprequest")
               || looksLikeStack
               || m.Contains("socialbots")
               || m.Contains("appsettings")
               || m.Contains("username/password")
               || message.Contains("://");
    }

    private static string SanitizeUserMessage(string? message)
    {
        if (string.IsNullOrWhiteSpace(message) || IsTechnicalMessage(message))
            return UserErrorMessages.Generic;
        return message.Trim();
    }
}
