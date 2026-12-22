using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("Permission")]
public class Permission
{
    [Key]
    public int Id { get; set; }

    [Required]
    [StringLength(100)]
    public string Code { get; set; } = string.Empty;

    [StringLength(150)]
    public string? Title { get; set; }

    public bool IsActive { get; set; } = true;

    [InverseProperty(nameof(RolePermission.Permission))]
    public virtual ICollection<RolePermission> RolePermissions { get; set; } = new List<RolePermission>();
}

[Table("RolePermission")]
public class RolePermission
{
    [Key]
    public int Id { get; set; }

    public int RoleId { get; set; }

    public int PermissionId { get; set; }

    [ForeignKey(nameof(RoleId))]
    [InverseProperty(nameof(Role.RolePermissions))]
    public virtual Role Role { get; set; } = null!;

    [ForeignKey(nameof(PermissionId))]
    [InverseProperty(nameof(Permission.RolePermissions))]
    public virtual Permission Permission { get; set; } = null!;
}
