using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

[Table("Credit")]
public partial class Credit
{
    [Key]
    public long Id { get; set; }

    public int? ByUserId { get; set; }

    public long? PriceAmount { get; set; }

    public long? Discount { get; set; }

    public long? FinalPrice { get; set; }

    public int? BankId { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? TransactionNumber { get; set; }

    public int? PaidTypeId { get; set; }

    public int? CompanyServiceId { get; set; }

    [StringLength(200)]
    public string? Description { get; set; }

    /// <summary>مسیر نسبی عکس رسید پرداخت (مثلاً برای تسویه بدهی توسط عضو).</summary>
    [StringLength(260)]
    public string? ReceiptImagePath { get; set; }

    public DateOnly? PaidDate { get; set; }

    public bool HaveDetail { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime? CreateDate { get; set; }

    public int? TypeId { get; set; }

    public int? DiscountSiteId { get; set; }

    public int? CustomerUserId { get; set; }

    public int? UserCompanyServiceId { get; set; }

    [ForeignKey("BankId")]
    [InverseProperty("Credits")]
    public virtual Bank? Bank { get; set; }

    [ForeignKey("CompanyServiceId")]
    [InverseProperty("Credits")]
    public virtual CompanyService? CompanyService { get; set; }

    [InverseProperty("Credit")]
    public virtual ICollection<CreditDetail> CreditDetails { get; set; } = new List<CreditDetail>();

    [ForeignKey("DiscountSiteId")]
    [InverseProperty("Credits")]
    public virtual DiscountSite? DiscountSite { get; set; }

    [ForeignKey("PaidTypeId")]
    [InverseProperty("Credits")]
    public virtual PaidType? PaidType { get; set; }

    [ForeignKey("TypeId")]
    [InverseProperty("Credits")]
    public virtual TypeService? Type { get; set; }

    [ForeignKey(nameof(CustomerUserId))]
    [InverseProperty(nameof(User.CustomerCredits))]
    public virtual User? CustomerUser { get; set; }

    [ForeignKey(nameof(UserCompanyServiceId))]
    public virtual UserCompanyService? UserCompanyService { get; set; }
}
