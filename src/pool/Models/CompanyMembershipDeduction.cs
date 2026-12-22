using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("CompanyMembershipDeduction")]
public class CompanyMembershipDeduction
{
    [Key]
    public int Id { get; set; }

    public int CompanyId { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal Amount { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal BalanceAfter { get; set; }

    public DateOnly DeductionDate { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [ForeignKey(nameof(CompanyId))]
    [InverseProperty(nameof(CompanySubscription.Deductions))]
    public virtual CompanySubscription CompanySubscription { get; set; } = null!;
}
