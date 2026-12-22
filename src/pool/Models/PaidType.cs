using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

[Table("PaidType")]
public partial class PaidType
{
    [Key]
    public int Id { get; set; }

    [StringLength(50)]
    public string PaidTypeName { get; set; } = null!;

    public int CompanyId { get; set; }

    public bool IsActive { get; set; }

    [InverseProperty("PaidType")]
    public virtual ICollection<Credit> Credits { get; set; } = new List<Credit>();
}
