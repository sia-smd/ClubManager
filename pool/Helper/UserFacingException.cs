namespace pool.Helper;

/// <summary>خطای کسب‌وکار که متن آن برای نمایش به کاربر امن است.</summary>
public sealed class UserFacingException : Exception
{
    public UserFacingException(string message) : base(message)
    {
    }

    public UserFacingException(string message, Exception inner) : base(message, inner)
    {
    }
}

/// <summary>خطای سرویس خارجی؛ جزئیات فنی فقط لاگ می‌شود.</summary>
public sealed class ExternalServiceException : Exception
{
    public string ServiceName { get; }
    public string UserMessage { get; }

    public ExternalServiceException(string serviceName, string userMessage, Exception? inner = null)
        : base($"{serviceName}: {userMessage}", inner)
    {
        ServiceName = serviceName;
        UserMessage = userMessage;
    }
}

public static class UserErrorMessages
{
    public const string Generic =
        "خطایی رخ داده است. لطفاً دوباره تلاش کنید یا با پشتیبانی تماس بگیرید.";

    public const string Bot =
        "خطایی در ارتباط با ربات رخ داده است. لطفاً با پشتیبانی تماس بگیرید.";

    public const string Database =
        "خطایی در ذخیره اطلاعات رخ داده است. لطفاً دوباره تلاش کنید یا با پشتیبانی تماس بگیرید.";

    public const string Network =
        "خطا در ارتباط با سرور. لطفاً اتصال اینترنت را بررسی کنید یا کمی بعد دوباره تلاش کنید.";
}
