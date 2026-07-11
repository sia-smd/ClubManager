using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("CompanySubscriptionPurchase")]
public class CompanySubscriptionPurchase
{
    [Key]
    public int Id { get; set; }

    public int CompanyId { get; set; }

    public int? CatalogItemId { get; set; }

    public int? PackageId { get; set; }

    [StringLength(200)]
    public string Description { get; set; } = null!;

    [Column(TypeName = "decimal(18, 0)")]
    public decimal Amount { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime PurchasedAt { get; set; } = DateTime.Now;

    public int? PurchasedByUserId { get; set; }

    [ForeignKey(nameof(CompanyId))]
    [InverseProperty(nameof(CompanySubscription.Purchases))]
    public virtual CompanySubscription CompanySubscription { get; set; } = null!;

    [ForeignKey(nameof(CatalogItemId))]
    public virtual SubscriptionCatalogItem? CatalogItem { get; set; }

    [ForeignKey(nameof(PackageId))]
    public virtual SubscriptionPackage? Package { get; set; }

    [ForeignKey(nameof(PurchasedByUserId))]
    public virtual User? PurchasedByUser { get; set; }
}
