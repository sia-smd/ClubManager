using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

[Table("CreditDetail")]
public partial class CreditDetail
{
    [Key]
    public long Id { get; set; }

    public long CreditId { get; set; }

    public int BuffetItemId { get; set; }

    public long? Price { get; set; }

    public long? Discount { get; set; }

    public int? Quantity { get; set; }

    [ForeignKey("BuffetItemId")]
    [InverseProperty("CreditDetails")]
    public virtual BuffetItem BuffetItem { get; set; } = null!;

    [ForeignKey("CreditId")]
    [InverseProperty("CreditDetails")]
    public virtual Credit Credit { get; set; } = null!;
}
