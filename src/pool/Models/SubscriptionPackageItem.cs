using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("SubscriptionPackageItem")]
public class SubscriptionPackageItem
{
    [Key]
    public int Id { get; set; }

    public int PackageId { get; set; }

    public int? CatalogItemId { get; set; }

    public SubscriptionItemType ItemType { get; set; }

    public int Quantity { get; set; } = 1;

    public SubscriptionDiscountType DiscountType { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal DiscountValue { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal OriginalPrice { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal FinalPrice { get; set; }

    [ForeignKey(nameof(PackageId))]
    [InverseProperty(nameof(SubscriptionPackage.Items))]
    public virtual SubscriptionPackage Package { get; set; } = null!;

    [ForeignKey(nameof(CatalogItemId))]
    [InverseProperty(nameof(SubscriptionCatalogItem.PackageItems))]
    public virtual SubscriptionCatalogItem? CatalogItem { get; set; }
}
