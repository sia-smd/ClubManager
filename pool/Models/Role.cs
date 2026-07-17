using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

public partial class Role
{
    [Key]
    public int Id { get; set; }

    [StringLength(50)]
    public string? RoleName { get; set; }

    [StringLength(50)]
    public string? FarsiName { get; set; }

    public bool? IsActive { get; set; }

    [InverseProperty("Role")]
    public virtual ICollection<UserCompany> UserCompanies { get; set; } = new List<UserCompany>();

    [InverseProperty(nameof(RolePermission.Role))]
    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}
