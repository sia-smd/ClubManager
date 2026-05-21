using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

[Table("TypeService")]
public partial class TypeService
{
    [Key]
    public int Id { get; set; }

    [StringLength(50)]
    public string? TypeServiceName { get; set; }

    [InverseProperty("Type")]
    public virtual ICollection<Credit> Credits { get; set; } = new List<Credit>();
}
