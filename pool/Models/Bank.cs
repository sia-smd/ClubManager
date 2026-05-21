using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

[Table("Bank")]
public partial class Bank
{
    [Key]
    public int Id { get; set; }

    [StringLength(50)]
    public string BankName { get; set; } = null!;

    [StringLength(50)]
    [Unicode(false)]
    public string? ApiKey { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? SecurityCode { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string? Username { get; set; }

    public bool? IsActive { get; set; }

    [InverseProperty("Bank")]
    public virtual ICollection<Credit> Credits { get; set; } = new List<Credit>();
}
