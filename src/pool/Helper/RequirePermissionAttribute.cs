using Microsoft.AspNetCore.Authorization;

namespace pool.Helper;

/// <summary>
/// دسترسی را از claimهای کاربر (پر شده از RolePermission در لاگین) چک می‌کند.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class RequirePermissionAttribute : AuthorizeAttribute
{
    public RequirePermissionAttribute(string permission)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permission);
        Policy = PermissionPolicyProvider.PolicyPrefix + permission;
    }
}
