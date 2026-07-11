using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

public partial class User
{
    [Key]
    public int Id { get; set; }

    [StringLength(50)]
    public string? FirstName { get; set; }

    [StringLength(50)]
    public string? LastName { get; set; }

    [StringLength(12)]
    public string? NationalId { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string Username { get; set; } = null!;

    [StringLength(100)]
    [Unicode(false)]
    public string Password { get; set; } = null!;

    [StringLength(11)]
    [Unicode(false)]
    public string? Mobile { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? RealPass { get; set; }

    public bool? IsActive { get; set; }

    public bool IsSuperAdmin { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime? CreateDate { get; set; }

    public int? Gender { get; set; }

    public DateOnly? BirthDate { get; set; }

    [StringLength(36)]
    [Unicode(false)]
    public string? ChatUserId { get; set; }

    public string? Description { get; set; }

    [InverseProperty("User")]
    public virtual ICollection<UserCompany> UserCompanies { get; set; } = new List<UserCompany>();

    [InverseProperty("User")]
    public virtual ICollection<UserCompanyService> UserCompanyServices { get; set; } = new List<UserCompanyService>();

    [InverseProperty("User")]
    public virtual ICollection<UserOridinaryCompany> UserOridinaryCompanies { get; set; } = new List<UserOridinaryCompany>();

    [InverseProperty(nameof(Credit.CustomerUser))]
    public virtual ICollection<Credit> CustomerCredits { get; set; } = new List<Credit>();
}
