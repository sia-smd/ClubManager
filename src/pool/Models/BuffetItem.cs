using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

public partial class BuffetItem
{
    [Key]
    public int Id { get; set; }

    public int CompanyId { get; set; }

    [StringLength(100)]
    public string ItemName { get; set; } = null!;

    [StringLength(50)]
    public string? Category { get; set; }

    public int Quantity { get; set; }

    [StringLength(20)]
    public string? Unit { get; set; }

    public long PurchasePrice { get; set; }

    public long SellingPrice { get; set; }

    public int? MinStockQuantity { get; set; }

    public DateOnly? ExpiryDate { get; set; }

    public bool? IsActive { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime? CreateDate { get; set; }

    [ForeignKey("CompanyId")]
    [InverseProperty("BuffetItems")]
    public virtual Company Company { get; set; } = null!;

    [InverseProperty("BuffetItem")]
    public virtual ICollection<CreditDetail> CreditDetails { get; set; } = new List<CreditDetail>();
}
