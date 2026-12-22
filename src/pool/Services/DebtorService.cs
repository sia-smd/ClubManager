using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class DebtorService
{
    private readonly PoolManagerContext _db;
    private readonly ClubNotifyService _notify;

    public DebtorService(PoolManagerContext db, ClubNotifyService notify)
    {
        _db = db;
        _notify = notify;
    }

    public async Task<List<DebtorListItemDto>> GetDebtorsAsync(int companyId)
    {
        var balances = await _db.UserPayments
            .AsNoTracking()
            .Where(p => p.UserCompanyService.CompanyService.CompanyId == companyId)
            .GroupBy(p => p.UserCompanyServiceId)
            .Select(g => new { EnrollmentId = g.Key, Balance = g.Sum(x => x.Amount) })
            .Where(x => x.Balance < 0)
            .ToListAsync();

        if (balances.Count == 0)
            return [];

        var enrollmentIds = balances.Select(b => b.EnrollmentId).ToList();
        var balanceMap = balances.ToDictionary(b => b.EnrollmentId, b => b.Balance);

        var enrollments = await _db.UserCompanyServices
            .AsNoTracking()
            .Include(e => e.User)
            .Include(e => e.CompanyService)
            .Where(e => enrollmentIds.Contains(e.Id))
            .Where(e => e.StatusId != EnrollmentStatus.Removed)
            .Where(e => e.UserId != null)
            .ToListAsync();

        return enrollments
            .GroupBy(e => e.UserId!.Value)
            .Select(g =>
            {
                var user = g.First().User;
                var name = ((user?.FirstName ?? "") + " " + (user?.LastName ?? "")).Trim();
                var packages = g
                    .Select(e =>
                    {
                        var bal = balanceMap.GetValueOrDefault(e.Id);
                        var debt = bal < 0 ? -bal : 0L;
                        return new DebtorPackageDebtDto
                        {
                            UserCompanyServiceId = e.Id,
                            ServiceName = e.CompanyService?.ServiceName ?? "پکیج",
                            DebtAmount = debt
                        };
                    })
                    .Where(p => p.DebtAmount > 0)
                    .OrderByDescending(p => p.DebtAmount)
                    .ToList();

                return new DebtorListItemDto
                {
                    UserId = g.Key,
                    FullName = string.IsNullOrWhiteSpace(name) ? "بدون نام" : name,
                    Mobile = user?.Mobile,
                    TotalDebt = packages.Sum(p => p.DebtAmount),
                    PackagesSummary = FormatPackagesSummary(packages),
                    Packages = packages
                };
            })
            .Where(d => d.TotalDebt > 0)
            .OrderByDescending(d => d.TotalDebt)
            .ThenBy(d => d.FullName)
            .ToList();
    }

    public static string FormatPackagesSummary(IEnumerable<DebtorPackageDebtDto> packages)
    {
        var list = packages?
            .Where(p => p.DebtAmount > 0)
            .OrderByDescending(p => p.DebtAmount)
            .ToList() ?? [];
        if (list.Count == 0)
            return "";
        return string.Join(" | ", list.Select(p =>
            $"{(string.IsNullOrWhiteSpace(p.ServiceName) ? "پکیج" : p.ServiceName)}: {p.DebtAmount:N0} ریال"));
    }

    public static string BuildDefaultDebtMessage(DebtorListItemDto debtor, string? clubName = null)
    {
        var name = string.IsNullOrWhiteSpace(debtor.FullName) ? "عضو گرامی" : debtor.FullName.Trim();
        var club = string.IsNullOrWhiteSpace(clubName) ? "باشگاه" : clubName.Trim();
        var packages = (debtor.Packages ?? [])
            .Where(p => p.DebtAmount > 0)
            .OrderByDescending(p => p.DebtAmount)
            .ToList();

        if (packages.Count == 0)
            return $"سلام {name}، در حال حاضر بدهی ثبت‌شده‌ای برای شما در {club} وجود ندارد.";

        var lines = new List<string>
        {
            $"سلام {name}، بدهی‌های شما در {club}:"
        };

        foreach (var p in packages)
        {
            var pkg = string.IsNullOrWhiteSpace(p.ServiceName) ? "پکیج" : p.ServiceName.Trim();
            lines.Add($"• {pkg}: {p.DebtAmount:N0} ریال");
        }

        if (packages.Count > 1)
            lines.Add($"جمع کل: {debtor.TotalDebt:N0} ریال");

        lines.Add("لطفاً نسبت به تسویه اقدام فرمایید.");
        return string.Join('\n', lines);
    }

    /// <summary>وضعیت بدهی یک عضو با شماره موبایل (برای ربات بله/تلگرام).</summary>
    public async Task<BotDebtStatusDto> GetDebtStatusByMobileAsync(int companyId, string? mobile)
    {
        var normalized = LoginIdentifierNormalizer.Normalize(mobile);
        if (!LoginIdentifierNormalizer.IsValidMobile(normalized))
        {
            return new BotDebtStatusDto
            {
                Found = false,
                Message = "شماره موبایل معتبر نیست. لطفاً با /link شماره صحیح را ثبت کنید."
            };
        }

        var clubName = await _db.Companies.AsNoTracking()
            .Where(c => c.Id == companyId)
            .Select(c => c.CompanyName)
            .FirstOrDefaultAsync();

        var user = await _db.Users.AsNoTracking()
            .Where(u => u.Mobile == normalized || u.Username == normalized)
            .Select(u => new { u.Id, u.FirstName, u.LastName, u.Mobile })
            .FirstOrDefaultAsync();

        if (user is null)
        {
            // تطبیق نرم‌تر (۰های اول / ۹۸)
            var candidates = await _db.Users.AsNoTracking()
                .Where(u => u.Mobile != null && u.Mobile != "")
                .Select(u => new { u.Id, u.FirstName, u.LastName, u.Mobile })
                .ToListAsync();
            var match = candidates.FirstOrDefault(u => LoginIdentifierNormalizer.AreEquivalent(u.Mobile, normalized));
            if (match is null)
            {
                return new BotDebtStatusDto
                {
                    Found = false,
                    Message = "با این شماره در باشگاه عضوی پیدا نشد. اگر عضو هستید، همان موبایل ثبت‌نام را بفرستید."
                };
            }

            user = match;
        }

        var debtors = await GetDebtorsAsync(companyId);
        var debtor = debtors.FirstOrDefault(d => d.UserId == user.Id);
        var fullName = ((user.FirstName ?? "") + " " + (user.LastName ?? "")).Trim();
        if (string.IsNullOrWhiteSpace(fullName))
            fullName = "عضو گرامی";

        if (debtor is null || debtor.TotalDebt <= 0)
        {
            return new BotDebtStatusDto
            {
                Found = true,
                UserId = user.Id,
                FullName = fullName,
                TotalDebt = 0,
                PackagesSummary = "",
                Packages = [],
                Message = $"سلام {fullName}، در حال حاضر بدهی ثبت‌شده‌ای برای شما{(string.IsNullOrWhiteSpace(clubName) ? "" : $" در {clubName}")} وجود ندارد ✅"
            };
        }

        return new BotDebtStatusDto
        {
            Found = true,
            UserId = debtor.UserId,
            FullName = debtor.FullName,
            TotalDebt = debtor.TotalDebt,
            PackagesSummary = debtor.PackagesSummary,
            Packages = debtor.Packages,
            Message = BuildDefaultDebtMessage(debtor, clubName)
        };
    }

    public async Task<SendSmsResultDto> SendDebtorsSmsAsync(
        int companyId,
        DebtorSendSmsRequestDto dto,
        int? sentByUserId,
        string? clubName)
    {
        if (dto.UserIds is not { Count: > 0 })
            return new SendSmsResultDto { Success = false, Message = "حداقل یک بدهکار انتخاب کنید" };

        var debtors = await GetDebtorsAsync(companyId);
        var selected = debtors.Where(d => dto.UserIds.Contains(d.UserId)).ToList();
        if (selected.Count == 0)
            return new SendSmsResultDto { Success = false, Message = "بدهکار انتخاب‌شده یافت نشد" };

        var mode = (dto.Mode ?? "default").Trim().ToLowerInvariant();
        var items = new List<PersonalizedSmsItemDto>();

        if (mode == "custom")
        {
            var body = (dto.CustomMessage ?? "").Trim();
            if (string.IsNullOrWhiteSpace(body))
                return new SendSmsResultDto { Success = false, Message = "متن پیامک را وارد کنید" };

            foreach (var d in selected)
            {
                items.Add(new PersonalizedSmsItemDto
                {
                    UserId = d.UserId,
                    MessageBody = body
                });
            }
        }
        else
        {
            foreach (var d in selected)
            {
                items.Add(new PersonalizedSmsItemDto
                {
                    UserId = d.UserId,
                    MessageBody = BuildDefaultDebtMessage(d, clubName)
                });
            }
        }

        return await _notify.SendPersonalizedAsync(
            companyId,
            items,
            sentByUserId,
            dto.ChannelSms,
            dto.ChannelBale,
            dto.BotIds);
    }
}
