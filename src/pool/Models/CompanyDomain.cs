using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

[Table("CompanyDomain")]
public sealed class CompanyDomain
{
    [Key, MaxLength(253), Unicode(false)]
    public string Host { get; set; } = string.Empty;
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;
}
