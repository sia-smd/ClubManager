using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

/// <summary>
/// پرداخت‌های عضو به‌ازای هر دوره. ستون Total مجموع Amount همان UserId است
/// و با تریگر دیتابیس بعد از Insert/Update Amount دوباره محاسبه می‌شود.
/// </summary>
[Table("UserPayment")]
public class UserPayment
{
    [Key]
    public long Id { get; set; }

    public int UserId { get; set; }

    /// <summary>دوره‌ای که این پرداخت مربوط به آن است (UserCompanyService).</summary>
    public int UserCompanyServiceId { get; set; }

    public long Amount { get; set; }

    /// <summary>مجموع Amountهای همین UserId (نگه‌داری‌شده با تریگر).</summary>
    public long Total { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime CreateDate { get; set; } = DateTime.Now;

    [ForeignKey(nameof(UserId))]
    [InverseProperty(nameof(User.UserPayments))]
    public virtual User User { get; set; } = null!;

    [ForeignKey(nameof(UserCompanyServiceId))]
    [InverseProperty(nameof(UserCompanyService.UserPayments))]
    public virtual UserCompanyService UserCompanyService { get; set; } = null!;
}
