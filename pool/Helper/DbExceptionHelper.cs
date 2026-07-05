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

        return ex.Message;
    }

    public static InvalidOperationException ToSaveException(DbUpdateException ex) =>
        new(GetSaveErrorMessage(ex), ex);

    private static string TranslateSqlError(SqlException sqlEx)
    {
        return sqlEx.Number switch
        {
            2601 or 2627 => "این رکورد قبلاً ثبت شده است (تکراری). اگر استاد قبلاً اضافه شده، ابتدا او را حذف کنید یا استاد دیگری انتخاب کنید.",
            547 => "ارتباط داده نامعتبر است. " + Simplify(sqlEx.Message),
            207 => "ستون در دیتابیس وجود ندارد. اپلیکیشن را یک‌بار restart کنید تا اسکیما به‌روز شود.",
            515 => "مقدار الزامی خالی است. " + Simplify(sqlEx.Message),
            _ => Simplify(sqlEx.Message)
        };
    }

    private static string Simplify(string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return message;
        var idx = message.IndexOf("The statement has been terminated", StringComparison.OrdinalIgnoreCase);
        return idx > 0 ? message[..idx].Trim() : message.Trim();
    }
}
