using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

[Table("Chart")]
public partial class Chart
{
    [Key]
    public int Id { get; set; }

    [StringLength(20)]
    public string ChartName { get; set; } = null!;

    [Column(TypeName = "decimal(3, 2)")]
    public decimal? ChartPercent { get; set; }

    public long? ChartFixPrice { get; set; }

    public int CompanyId { get; set; }

    public int? TotalUsage { get; set; }

    public int? TotalSpend { get; set; }

    public bool? IsActive { get; set; }

    [InverseProperty("Chart")]
    public virtual ICollection<UserOridinaryCompany> UserOridinaryCompanies { get; set; } = new List<UserOridinaryCompany>();
}
