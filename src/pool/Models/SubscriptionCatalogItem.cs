using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("SubscriptionCatalogItem")]
public class SubscriptionCatalogItem
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string Name { get; set; } = null!;

    [StringLength(500)]
    public string? Description { get; set; }

    public SubscriptionItemType ItemType { get; set; }

    public int Quantity { get; set; } = 1;

    public SubscriptionDiscountType DiscountType { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal DiscountValue { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal OriginalPrice { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal Price { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal MembershipCredit { get; set; }

    public int SmsQuantity { get; set; }

    public bool EnablesChat { get; set; }

    /// <summary>اگر true، خرید این آیتم قابلیت ربات را برای باشگاه فعال می‌کند.</summary>
    public bool EnablesBot { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [InverseProperty(nameof(SubscriptionPackageItem.CatalogItem))]
    public virtual ICollection<SubscriptionPackageItem> PackageItems { get; set; } = new List<SubscriptionPackageItem>();
}
