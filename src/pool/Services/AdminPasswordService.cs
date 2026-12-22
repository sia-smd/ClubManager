using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;

namespace pool.Services;

public static class AdminPasswordService
{
    public static async Task<bool> SetPasswordAsync(PoolManagerContext db, string loginId, string newPassword, ILogger? logger = null)
    {
        var loginInput = loginId.Trim();
        if (string.IsNullOrWhiteSpace(loginInput))
            throw new InvalidOperationException("شناسه ورود نامعتبر است");

        if (string.IsNullOrWhiteSpace(newPassword))
            throw new InvalidOperationException("رمز عبور جدید الزامی است");

        var users = await db.Users.ToListAsync();
        var user = users.FirstOrDefault(u => UserLoginMatcher.Matches(u, loginInput));

        if (user is null)
            return false;

        user.Password = PasswordHasher.ToMd5HexUnicode(newPassword);
        user.RealPass = newPassword;
        user.IsActive = true;
        await db.SaveChangesAsync();

        logger?.LogWarning("Password reset for user Id={UserId}, loginId={LoginId}", user.Id, loginInput);
        return true;
    }
}
