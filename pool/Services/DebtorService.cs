using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class DebtorService
{
    private readonly PoolManagerContext _db;
    private readonly CompanySubscriptionService _subscriptionService;

    public DebtorService(PoolManagerContext db, CompanySubscriptionService subscriptionService)
    {
        _db = db;
        _subscriptionService = subscriptionService;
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
                    PackagesSummary = string.Join("، ", packages.Select(p => p.ServiceName)),
                    Packages = packages
                };
            })
            .Where(d => d.TotalDebt > 0)
            .OrderByDescending(d => d.TotalDebt)
            .ThenBy(d => d.FullName)
            .ToList();
    }

    public static string BuildDefaultDebtMessage(DebtorListItemDto debtor, string? clubName = null)
    {
        var name = string.IsNullOrWhiteSpace(debtor.FullName) ? "عضو گرامی" : debtor.FullName.Trim();
        var debtText = debtor.TotalDebt.ToString("N0");
        var packages = string.IsNullOrWhiteSpace(debtor.PackagesSummary) ? "دوره ثبت‌نامی" : debtor.PackagesSummary;
        var club = string.IsNullOrWhiteSpace(clubName) ? "باشگاه" : clubName.Trim();
        return $"سلام {name}، شما مبلغ {debtText} ریال بدهی بابت «{packages}» در {club} دارید. لطفاً نسبت به تسویه اقدام فرمایید.";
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

        return await _subscriptionService.SendPersonalizedSmsAsync(companyId, items, sentByUserId);
    }
}
