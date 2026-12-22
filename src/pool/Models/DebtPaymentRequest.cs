using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("DebtPaymentRequest")]
public class DebtPaymentRequest
{
    [Key]
    public long Id { get; set; }

    public int CompanyId { get; set; }

    public int UserId { get; set; }

    public int UserCompanyServiceId { get; set; }

    public long Amount { get; set; }

    /// <summary>بدهی عضو در لحظه ثبت درخواست (ریال).</summary>
    public long DebtAtSubmit { get; set; }

    [Required]
    [StringLength(260)]
    public string ReceiptImagePath { get; set; } = string.Empty;

    /// <summary>Pending | Approved | Rejected</summary>
    [Required]
    [StringLength(20)]
    public string Status { get; set; } = "Pending";

    [Column(TypeName = "smalldatetime")]
    public DateTime CreateDate { get; set; } = DateTime.Now;

    public int? ReviewedByUserId { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime? ReviewedAt { get; set; }

    [StringLength(300)]
    public string? ReviewNote { get; set; }

    public long? CreditId { get; set; }

    [ForeignKey(nameof(CompanyId))]
    public virtual Company Company { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public virtual User User { get; set; } = null!;

    [ForeignKey(nameof(UserCompanyServiceId))]
    public virtual UserCompanyService UserCompanyService { get; set; } = null!;

    [ForeignKey(nameof(ReviewedByUserId))]
    public virtual User? ReviewedByUser { get; set; }

    [ForeignKey(nameof(CreditId))]
    public virtual Credit? Credit { get; set; }
}
