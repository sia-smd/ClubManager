using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

public partial class DiscountSite
{
    [Key]
    public int Id { get; set; }

    [StringLength(100)]
    public string? SiteName { get; set; }

    [Column(TypeName = "decimal(5, 2)")]
    public decimal? DiscountPercent { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? StartDate { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? EndDate { get; set; }

    public bool? IsActive { get; set; }

    public int? CompanyId { get; set; }

    [ForeignKey("CompanyId")]
    [InverseProperty("DiscountSites")]
    public virtual Company? Company { get; set; }

    [InverseProperty("DiscountSite")]
    public virtual ICollection<Credit> Credits { get; set; } = new List<Credit>();
}
