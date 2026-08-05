using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace pool.Helper;

public static class DbExceptionHelper
{
    public static string GetSaveErrorMessage(Exception ex)
    {
        for (var current = ex; current != null; current = current.InnerException)
        {
            if (current is SqlException sqlEx)
            {
                return TranslateSqlError(sqlEx);
            }
        }

        if (ex is DbUpdateException)
            return "خطا در ذخیره اطلاعات دیتابیس. لطفاً اپلیکیشن را restart کنید تا اسکیمای دیتابیس به‌روز شود.";

        return "خطایی در ذخیره اطلاعات رخ داده است. لطفاً دوباره تلاش کنید یا با پشتیبانی تماس بگیرید.";
    }

    public static InvalidOperationException ToSaveException(DbUpdateException ex) =>
        new(GetSaveErrorMessage(ex), ex);

    private static string TranslateSqlError(SqlException sqlEx)
    {
        return sqlEx.Number switch
        {
            2601 or 2627 => "این رکورد قبلاً ثبت شده است (تکراری). اگر استاد قبلاً اضافه شده، ابتدا او را حذف کنید یا استاد دیگری انتخاب کنید.",
            547 => "ارتباط داده نامعتبر است. لطفاً ورودی‌ها را بررسی کنید.",
            207 => "ساختار دیتابیس به‌روز نیست. لطفاً با پشتیبانی تماس بگیرید.",
            515 => "مقدار الزامی خالی است. لطفاً فیلدهای ضروری را پر کنید.",
            _ => "خطایی در ذخیره اطلاعات رخ داده است. لطفاً دوباره تلاش کنید یا با پشتیبانی تماس بگیرید."
        };
    }

    private static string Simplify(string message)
    {
        // جزئیات انگلیسی SQL را به کاربر نشان نده
        if (string.IsNullOrWhiteSpace(message)) return message;
        return "خطایی در ذخیره اطلاعات رخ داده است. لطفاً دوباره تلاش کنید یا با پشتیبانی تماس بگیرید.";
    }
}
