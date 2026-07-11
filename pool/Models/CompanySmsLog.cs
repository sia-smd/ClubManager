using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("CompanySmsLog")]
public class CompanySmsLog
{
    [Key]
    public int Id { get; set; }

    public int CompanyId { get; set; }

    [StringLength(11)]
    public string? RecipientMobile { get; set; }

    [StringLength(500)]
    public string? MessageBody { get; set; }

    public int SmsUnits { get; set; } = 1;

    [Column(TypeName = "smalldatetime")]
    public DateTime SentAt { get; set; } = DateTime.Now;

    public int? SentByUserId { get; set; }

    [ForeignKey(nameof(CompanyId))]
    [InverseProperty(nameof(CompanySubscription.SmsLogs))]
    public virtual CompanySubscription CompanySubscription { get; set; } = null!;

    [ForeignKey(nameof(SentByUserId))]
    public virtual User? SentByUser { get; set; }
}
