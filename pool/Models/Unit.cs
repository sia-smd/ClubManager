using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

public partial class Unit
{
    [Key]
    public int Id { get; set; }

    [StringLength(50)]
    public string UnitName { get; set; } = null!;

    public int? ParentId { get; set; }

    public int? CompanyId { get; set; }

    public bool? Isactive { get; set; }

    [InverseProperty("Unit")]
    public virtual ICollection<UserCompany> UserCompanies { get; set; } = new List<UserCompany>();
}
