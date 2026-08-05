using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using pool.Configuration;
using pool.Services;

namespace pool.Controllers;

/// <summary>
/// API عمومی برای ربات بله/تلگرام (احراز با X-Api-Key، بدون کوکی).
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/bot")]
public class BotApiController : ControllerBase
{
    private readonly DebtorService _debtorService;
    private readonly AttendanceService _attendanceService;
    private readonly BotClassesService _classesService;
    private readonly BotApiOptions _options;

    public BotApiController(
        DebtorService debtorService,
        AttendanceService attendanceService,
        BotClassesService classesService,
        IOptions<BotApiOptions> options)
    {
        _debtorService = debtorService;
        _attendanceService = attendanceService;
        _classesService = classesService;
        _options = options.Value;
    }

    [HttpGet("debt")]
    [HttpPost("debt")]
    public async Task<IActionResult> Debt(
        [FromQuery] string? mobile,
        [FromQuery] int? companyId,
        [FromBody] BotMemberRequest? body,
        CancellationToken ct)
    {
        var gate = Gate(out var cid, mobile, companyId, body, out var phone);
        if (gate is not null) return gate;

        var status = await _debtorService.GetDebtStatusByMobileAsync(cid, phone);
        return Ok(new
        {
            message = status.Message,
            type = "success",
            code = "0",
            data = status
        });
    }

    /// <summary>
    /// حضور و غیاب عضو تا امروز (جلسات آینده نیست).
    /// GET /api/bot/attendance?mobile=09...
    /// </summary>
    [HttpGet("attendance")]
    [HttpPost("attendance")]
    public async Task<IActionResult> Attendance(
        [FromQuery] string? mobile,
        [FromQuery] int? companyId,
        [FromBody] BotMemberRequest? body,
        CancellationToken ct)
    {
        var gate = Gate(out var cid, mobile, companyId, body, out var phone);
        if (gate is not null) return gate;

        var status = await _attendanceService.GetAttendanceStatusByMobileAsync(cid, phone);
        return Ok(new
        {
            message = status.Message,
            type = "success",
            code = "0",
            data = status
        });
    }

    /// <summary>
    /// کلاس‌های عضو — کلاس امروز مشخص‌تر نمایش داده می‌شود.
    /// GET /api/bot/my-classes?mobile=09...
    /// </summary>
    [HttpGet("my-classes")]
    [HttpPost("my-classes")]
    public async Task<IActionResult> MyClasses(
        [FromQuery] string? mobile,
        [FromQuery] int? companyId,
        [FromBody] BotMemberRequest? body,
        CancellationToken ct)
    {
        var gate = Gate(out var cid, mobile, companyId, body, out var phone);
        if (gate is not null) return gate;

        var status = await _classesService.GetMyClassesByMobileAsync(cid, phone);
        return Ok(new
        {
            message = status.Message,
            type = "success",
            code = "0",
            data = status
        });
    }

    /// <summary>
    /// کلاس‌های فعال قابل ثبت‌نام در باشگاه.
    /// GET /api/bot/available-classes
    /// </summary>
    [HttpGet("available-classes")]
    [HttpPost("available-classes")]
    public async Task<IActionResult> AvailableClasses(
        [FromQuery] string? mobile,
        [FromQuery] int? companyId,
        [FromBody] BotMemberRequest? body,
        CancellationToken ct)
    {
        var gate = Gate(out var cid, mobile, companyId, body, out _);
        if (gate is not null) return gate;

        var status = await _classesService.GetAvailableClassesAsync(cid);
        return Ok(new
        {
            message = status.Message,
            type = "success",
            code = "0",
            data = status
        });
    }

    private IActionResult? Gate(
        out int cid,
        string? mobile,
        int? companyId,
        BotMemberRequest? body,
        out string? phone)
    {
        cid = 0;
        phone = null;

        if (!_options.Enabled || string.IsNullOrWhiteSpace(_options.ApiKey))
            return StatusCode(503, new { message = "API ربات غیرفعال است." });

        if (!Request.Headers.TryGetValue("X-Api-Key", out var key) ||
            !string.Equals(key.ToString(), _options.ApiKey, StringComparison.Ordinal))
            return Unauthorized(new { message = "ApiKey نامعتبر است." });

        phone = !string.IsNullOrWhiteSpace(mobile) ? mobile : body?.Mobile;
        if (string.IsNullOrWhiteSpace(phone) && Request.HasFormContentType)
            phone = Request.Form["mobile"].FirstOrDefault();

        cid = companyId ?? body?.CompanyId ?? _options.DefaultCompanyId;
        if (cid <= 0)
            return BadRequest(new { message = "companyId مشخص نیست." });

        return null;
    }

    public class BotMemberRequest
    {
        public string? Mobile { get; set; }
        public int? CompanyId { get; set; }
    }
}
