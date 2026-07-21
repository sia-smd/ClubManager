using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

public partial class UserCompanyService
{
    [Key]
    public int Id { get; set; }

    public int? UserId { get; set; }

    public int CompanyServiceId { get; set; }

    public int? SessionsBuy { get; set; }

    public int? SessionsLeft { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime StartDate { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime EndDate { get; set; }

    public long Price { get; set; }

    public int? Discount { get; set; }

    public long FinalPrice { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime? PurchaseDate { get; set; }

    public int StatusId { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string? PaymentStatus { get; set; }

    public int? ByuserId { get; set; }

    [ForeignKey("CompanyServiceId")]
    [InverseProperty("UserCompanyServices")]
    public virtual CompanyService CompanyService { get; set; } = null!;

    [ForeignKey("UserId")]
    [InverseProperty("UserCompanyServices")]
    public virtual User? User { get; set; }

    [InverseProperty(nameof(UserSession.UserCompanyService))]
    public virtual ICollection<UserSession> UserSessions { get; set; } = new List<UserSession>();

    [InverseProperty(nameof(UserPayment.UserCompanyService))]
    public virtual ICollection<UserPayment> UserPayments { get; set; } = new List<UserPayment>();
}
