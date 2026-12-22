using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

[Table("UserCompany")]
public partial class UserCompany
{
    [Key]
    public int Id { get; set; }

    public int UserId { get; set; }

    public int CompanyId { get; set; }

    public int UnitId { get; set; }

    public int RoleId { get; set; }

    [Column("FIxPrice")]
    public int? FixPrice { get; set; }

    public double? Percent { get; set; }

    [Column("tax")]
    public double? Tax { get; set; }

    public bool IsActive { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime CreateDate { get; set; }

    [ForeignKey("RoleId")]
    [InverseProperty("UserCompanies")]
    public virtual Role Role { get; set; } = null!;

    [ForeignKey("UnitId")]
    [InverseProperty("UserCompanies")]
    public virtual Unit Unit { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("UserCompanies")]
    public virtual User User { get; set; } = null!;

    [ForeignKey("CompanyId")]
    [InverseProperty("UserCompanies")]
    public virtual Company Company { get; set; } = null!;
}
