using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("SubscriptionPackage")]
public class SubscriptionPackage
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string Name { get; set; } = null!;

    [StringLength(500)]
    public string? Description { get; set; }

    [Column(TypeName = "decimal(18, 0)")]
    public decimal Price { get; set; }

    public bool IsActive { get; set; } = true;

    public int SortOrder { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    [InverseProperty(nameof(SubscriptionPackageItem.Package))]
    public virtual ICollection<SubscriptionPackageItem> Items { get; set; } = new List<SubscriptionPackageItem>();
}
