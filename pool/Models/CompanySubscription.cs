using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("CompanySubscription")]
public class CompanySubscription
{
    [Key]
    public int CompanyId { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal MembershipBalance { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal DailyDeductionRate { get; set; }

    public int SmsBalance { get; set; }

    public bool HasChat { get; set; }

    /// <summary>فعال‌سازی ربات بله/تلگرام برای باشگاه (قابلیت پولی).</summary>
    public bool HasBot { get; set; }

    public DateOnly? LastDailyDeductionDate { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    [ForeignKey(nameof(CompanyId))]
    [InverseProperty(nameof(Company.CompanySubscription))]
    public virtual Company Company { get; set; } = null!;

    [InverseProperty(nameof(CompanyMembershipDeduction.CompanySubscription))]
    public virtual ICollection<CompanyMembershipDeduction> Deductions { get; set; } = new List<CompanyMembershipDeduction>();

    [InverseProperty(nameof(CompanySmsLog.CompanySubscription))]
    public virtual ICollection<CompanySmsLog> SmsLogs { get; set; } = new List<CompanySmsLog>();

    [InverseProperty(nameof(CompanySubscriptionPurchase.CompanySubscription))]
    public virtual ICollection<CompanySubscriptionPurchase> Purchases { get; set; } = new List<CompanySubscriptionPurchase>();
}
