using Microsoft.EntityFrameworkCore;
using pool.Helper;
using pool.Models;
using pool.Models.Dtos.Admin;

namespace pool.Services;

public class DebtPaymentService
{
    private readonly PoolManagerContext _db;

    public DebtPaymentService(PoolManagerContext db)
    {
        _db = db;
    }

    public async Task<DebtPaymentListResultDto> GetListAsync(int companyId, DebtPaymentListFilterDto? filter = null)
    {
        var status = filter?.Status;
        var query = _db.DebtPaymentRequests
            .AsNoTracking()
            .Include(r => r.User)
            .Include(r => r.UserCompanyService)
                .ThenInclude(e => e.CompanyService)
            .Include(r => r.ReviewedByUser)
            .Where(r => r.CompanyId == companyId);

        if (string.IsNullOrWhiteSpace(status)
            || string.Equals(status, DebtPaymentRequestStatus.Pending, StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(r => r.Status == DebtPaymentRequestStatus.Pending);
        }
        else if (!string.Equals(status, "All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(r => r.Status == status);
        }

        if (filter?.CompanyServiceId is > 0)
            query = query.Where(r => r.UserCompanyService.CompanyServiceId == filter.CompanyServiceId);

        if (!string.IsNullOrWhiteSpace(filter?.MemberSearch))
        {
            var term = filter.MemberSearch.Trim();
            var digits = new string(term.Where(char.IsDigit).ToArray());
            query = query.Where(r =>
                ((r.User.FirstName ?? "") + " " + (r.User.LastName ?? "")).Contains(term)
                || (r.User.Mobile != null && r.User.Mobile.Contains(term))
                || (digits.Length >= 3 && r.User.Mobile != null && r.User.Mobile.Contains(digits)));
        }

        var list = await query
            .OrderBy(r => r.Status == DebtPaymentRequestStatus.Pending ? 0 : 1)
            .ThenByDescending(r => r.CreateDate)
            .ThenByDescending(r => r.Id)
            .ToListAsync();

        var items = list.Select(r =>
        {
            var name = ((r.User.FirstName ?? "") + " " + (r.User.LastName ?? "")).Trim();
            var reviewer = r.ReviewedByUser is null
                ? null
                : ((r.ReviewedByUser.FirstName ?? "") + " " + (r.ReviewedByUser.LastName ?? "")).Trim();

            return new DebtPaymentRequestListItemDto
            {
                Id = r.Id,
                UserId = r.UserId,
                MemberName = string.IsNullOrWhiteSpace(name) ? $"کاربر {r.UserId}" : name,
                Mobile = r.User.Mobile,
                UserCompanyServiceId = r.UserCompanyServiceId,
                ServiceName = r.UserCompanyService.CompanyService.ServiceName,
                Amount = r.Amount,
                DebtAtSubmit = r.DebtAtSubmit,
                ReceiptImagePath = r.ReceiptImagePath,
                Status = r.Status,
                StatusFarsi = DebtPaymentRequestStatus.ToFarsi(r.Status),
                CreateDate = r.CreateDate.ToString("yyyy-MM-dd HH:mm"),
                ReviewedAt = r.ReviewedAt?.ToString("yyyy-MM-dd HH:mm"),
                ReviewedByName = string.IsNullOrWhiteSpace(reviewer) ? null : reviewer,
                ReviewNote = r.ReviewNote
            };
        }).ToList();

        var classes = await _db.DebtPaymentRequests
            .AsNoTracking()
            .Where(r => r.CompanyId == companyId)
            .Select(r => new { r.UserCompanyService.CompanyServiceId, r.UserCompanyService.CompanyService.ServiceName })
            .Distinct()
            .OrderBy(x => x.ServiceName)
            .Select(x => new LookupItemDto { Id = x.CompanyServiceId, Name = x.ServiceName })
            .ToListAsync();

        return new DebtPaymentListResultDto
        {
            Items = items,
            Classes = classes
        };
    }

    public async Task<List<MyDebtPaymentListItemDto>> GetMyListAsync(int userId, int companyId)
    {
        var list = await _db.DebtPaymentRequests
            .AsNoTracking()
            .Include(r => r.UserCompanyService)
                .ThenInclude(e => e.CompanyService)
            .Where(r => r.UserId == userId && r.CompanyId == companyId)
            .OrderByDescending(r => r.CreateDate)
            .ThenByDescending(r => r.Id)
            .ToListAsync();

        return list.Select(r => new MyDebtPaymentListItemDto
        {
            Id = r.Id,
            ServiceName = r.UserCompanyService.CompanyService.ServiceName,
            Amount = r.Amount,
            DebtAtSubmit = r.DebtAtSubmit,
            ReceiptImagePath = r.ReceiptImagePath,
            Status = r.Status,
            StatusFarsi = DebtPaymentRequestStatus.ToFarsi(r.Status),
            CreateDate = r.CreateDate.ToString("yyyy-MM-dd HH:mm"),
            ReviewedAt = r.ReviewedAt?.ToString("yyyy-MM-dd HH:mm"),
            ReviewNote = r.ReviewNote
        }).ToList();
    }

    public async Task ApproveAsync(long requestId, int companyId, int reviewerUserId, string? reviewNote)
    {
        await using var tx = await _db.Database.BeginTransactionAsync();
        try
        {
            var request = await _db.DebtPaymentRequests
                .Include(r => r.UserCompanyService)
                .FirstOrDefaultAsync(r => r.Id == requestId && r.CompanyId == companyId);

            if (request is null)
                throw new InvalidOperationException("درخواست یافت نشد");

            if (request.Status != DebtPaymentRequestStatus.Pending)
                throw new InvalidOperationException("این درخواست قبلاً بررسی شده است");

            var balance = await _db.UserPayments
                .Where(p => p.UserCompanyServiceId == request.UserCompanyServiceId)
                .SumAsync(p => (long?)p.Amount) ?? 0L;
            var debt = balance < 0 ? -balance : 0L;
            if (debt <= 0)
                throw new InvalidOperationException("برای این دوره دیگر بدهی وجود ندارد");
            if (request.Amount > debt)
                throw new InvalidOperationException("مبلغ درخواست بیشتر از بدهی فعلی است");

            var priorCredit = await _db.Credits
                .AsNoTracking()
                .Where(c => c.UserCompanyServiceId == request.UserCompanyServiceId)
                .OrderByDescending(c => c.Id)
                .Select(c => new { c.TypeId, c.PaidTypeId, c.BankId })
                .FirstOrDefaultAsync();

            var credit = new Credit
            {
                ByUserId = reviewerUserId,
                CustomerUserId = request.UserId,
                UserCompanyServiceId = request.UserCompanyServiceId,
                CompanyServiceId = request.UserCompanyService.CompanyServiceId,
                PriceAmount = request.Amount,
                Discount = 0,
                FinalPrice = request.Amount,
                PaidDate = DateOnly.FromDateTime(DateTime.Today),
                HaveDetail = false,
                CreateDate = DateTime.Now,
                TypeId = priorCredit?.TypeId,
                PaidTypeId = priorCredit?.PaidTypeId,
                BankId = priorCredit?.BankId,
                Description = "تأیید پرداخت بدهی عضو",
                ReceiptImagePath = request.ReceiptImagePath
            };
            _db.Credits.Add(credit);
            await _db.SaveChangesAsync();

            _db.UserPayments.Add(new UserPayment
            {
                UserId = request.UserId,
                UserCompanyServiceId = request.UserCompanyServiceId,
                Amount = request.Amount,
                CreateDate = DateTime.Now
            });

            request.Status = DebtPaymentRequestStatus.Approved;
            request.ReviewedByUserId = reviewerUserId;
            request.ReviewedAt = DateTime.Now;
            request.ReviewNote = string.IsNullOrWhiteSpace(reviewNote) ? null : reviewNote.Trim();
            request.CreditId = credit.Id;

            await _db.SaveChangesAsync();
            await tx.CommitAsync();
        }
        catch
        {
            await tx.RollbackAsync();
            throw;
        }
    }

    public async Task RejectAsync(long requestId, int companyId, int reviewerUserId, string? reviewNote)
    {
        var request = await _db.DebtPaymentRequests
            .FirstOrDefaultAsync(r => r.Id == requestId && r.CompanyId == companyId);

        if (request is null)
            throw new InvalidOperationException("درخواست یافت نشد");

        if (request.Status != DebtPaymentRequestStatus.Pending)
            throw new InvalidOperationException("این درخواست قبلاً بررسی شده است");

        request.Status = DebtPaymentRequestStatus.Rejected;
        request.ReviewedByUserId = reviewerUserId;
        request.ReviewedAt = DateTime.Now;
        request.ReviewNote = string.IsNullOrWhiteSpace(reviewNote) ? null : reviewNote.Trim();
        await _db.SaveChangesAsync();
    }
}
