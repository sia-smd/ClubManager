using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

[Table("UserOridinaryCompany")]
public partial class UserOridinaryCompany
{
    [Key]
    public int Id { get; set; }

    public int CompanyId { get; set; }

    public int? ChartId { get; set; }

    public bool IsActive { get; set; }

    public int UserId { get; set; }

    [ForeignKey("ChartId")]
    [InverseProperty("UserOridinaryCompanies")]
    public virtual Chart? Chart { get; set; }

    [ForeignKey("CompanyId")]
    [InverseProperty("UserOridinaryCompanies")]
    public virtual Company Company { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("UserOridinaryCompanies")]
    public virtual User User { get; set; } = null!;
}
