using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

[Table("Company")]
public partial class Company
{
    [Key]
    public int Id { get; set; }

    [StringLength(50)]
    public string? CompanyName { get; set; }

    public string? Description { get; set; }

    public int? ParentId { get; set; }

    public string? Address { get; set; }

    [StringLength(11)]
    [Unicode(false)]
    public string? Phone { get; set; }

    public int? Status { get; set; }

    [Column(TypeName = "decimal(2, 2)")]
    public decimal? PercentSharing { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime? ExpireDate { get; set; }

    public int MemberShip { get; set; }

    public int? PaymentId { get; set; }

    public bool? IsActive { get; set; }

    [StringLength(36)]
    [Unicode(false)]
    public string? ChatChannelId { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime CreateDate { get; set; }

    [InverseProperty("Company")]
    public virtual ICollection<Bank> Banks { get; set; } = new List<Bank>();

    [InverseProperty("Company")]
    public virtual ICollection<BuffetItem> BuffetItems { get; set; } = new List<BuffetItem>();

    [InverseProperty("Company")]
    public virtual ICollection<CompanyService> CompanyServices { get; set; } = new List<CompanyService>();

    [InverseProperty("Company")]
    public virtual ICollection<DiscountSite> DiscountSites { get; set; } = new List<DiscountSite>();

    [InverseProperty("Company")]
    public virtual ICollection<UserOridinaryCompany> UserOridinaryCompanies { get; set; } = new List<UserOridinaryCompany>();

    [InverseProperty("Company")]
    public virtual ICollection<UserCompany> UserCompanies { get; set; } = new List<UserCompany>();

    [InverseProperty(nameof(CompanySubscription.Company))]
    public virtual CompanySubscription? CompanySubscription { get; set; }
}
