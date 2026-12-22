using System.Globalization;
using Microsoft.EntityFrameworkCore;
using pool.Models;

namespace pool.Services;

public sealed class CompanyHostContext
{
    public int? CompanyId { get; set; }

    public static string Normalize(string value)
    {
        var host = value.Trim().TrimEnd('.');
        try { host = new IdnMapping().GetAscii(host).ToLowerInvariant(); }
        catch (ArgumentException) { throw new InvalidOperationException("دامنه واردشده معتبر نیست"); }
        if (host.Length > 253 || !host.Contains('.') ||
            Uri.CheckHostName(host) != UriHostNameType.Dns ||
            host.Split('.').Any(label => label.Length is 0 or > 63 ||
                label[0] == '-' || label[^1] == '-' ||
                label.Any(c => !(c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-'))))
            throw new InvalidOperationException("دامنه را بدون https، مسیر یا پورت وارد کنید؛ مانند club.example.ir");
        return host;
    }

    public static string[] SharedHosts(IConfiguration config) =>
        config.GetSection("Tenancy:SharedHosts").Get<string[]>()
        ?? ["poolmanager.bamdad.co", "localhost", "127.0.0.1", "::1"];

    public static async Task<string[]> ValidateAsync(IEnumerable<string>? domains, int companyId,
        PoolManagerContext db, IConfiguration config)
    {
        var hosts = (domains ?? []).Select(Normalize).Distinct().ToArray();
        if (hosts.Any(h => SharedHosts(config).Contains(h, StringComparer.OrdinalIgnoreCase)))
            throw new InvalidOperationException("دامنه اصلی سامانه را نمی‌توان به یک باشگاه اختصاص داد");
        if (await db.CompanyDomains.AnyAsync(d => hosts.Contains(d.Host) && d.CompanyId != companyId))
            throw new InvalidOperationException("این دامنه قبلاً به باشگاه دیگری اختصاص یافته است");
        return hosts;
    }
}
