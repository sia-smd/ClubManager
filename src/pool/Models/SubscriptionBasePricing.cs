using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("SubscriptionBasePricing")]
public class SubscriptionBasePricing
{
    [Key]
    public int Id { get; set; } = 1;

    [Column(TypeName = "decimal(18, 0)")]
    public decimal MembershipUnitPrice { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal MembershipUnitCredit { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal SmsUnitPrice { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal ChatUnitPricePerDay { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal BotUnitPrice { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime UpdatedAt { get; set; } = DateTime.Now;
}
