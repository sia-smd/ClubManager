using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

public partial class CompanyService
{
    [Key]
    public int Id { get; set; }

    public int CompanyId { get; set; }

    [StringLength(100)]
    public string ServiceName { get; set; } = null!;

    public int Price { get; set; }

    public int? Session { get; set; }

    public int? DurationDays { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly EndDate { get; set; }

    [StringLength(500)]
    public string? Description { get; set; }

    public bool? IsActive { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime? CreatedAt { get; set; }

    [StringLength(36)]
    [Unicode(false)]
    public string? ChatGroupId { get; set; }

    [ForeignKey("CompanyId")]
    [InverseProperty("CompanyServices")]
    public virtual Company Company { get; set; } = null!;

    [InverseProperty("CompanyService")]
    public virtual ICollection<Credit> Credits { get; set; } = new List<Credit>();

    [InverseProperty("CompanyService")]
    public virtual ICollection<UserCompanyService> UserCompanyServices { get; set; } = new List<UserCompanyService>();

    [InverseProperty(nameof(ClassSchedule.CompanyService))]
    public virtual ClassSchedule? ClassSchedule { get; set; }
}
