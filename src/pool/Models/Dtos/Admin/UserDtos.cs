namespace pool.Models.Dtos.Admin;

public class UserListItemDto
{
    public int Id { get; set; }
    public int RoleId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string Username { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public string? NationalId { get; set; }
    public string? RoleName { get; set; }
    public string? RoleFarsiName { get; set; }
    public bool IsActive { get; set; }
}

public class UserCreateDto
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public int RoleId { get; set; }
}

public class UserUpdateDto
{
    public int UserId { get; set; }
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string NationalId { get; set; } = string.Empty;
    public int RoleId { get; set; }
}

public class UserDeleteDto
{
    public int UserId { get; set; }
}

public class NationalIdCheckDto
{
    public string? NationalId { get; set; }
    public string? Mobile { get; set; }
    public int? ExcludeUserId { get; set; }
}

public class UserLookupResultDto
{
    public bool Found { get; set; }
    public int? UserId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Mobile { get; set; }
    public string? NationalId { get; set; }
    public bool AlreadyInCompany { get; set; }
    public bool IsSystemSuperAdmin { get; set; }
    public int? ClubRoleId { get; set; }
    public string? ClubRoleName { get; set; }
}

public class UserCreateResultDto : UserListItemDto
{
    public bool NationalIdAlreadyInSystem { get; set; }
    public bool AddedToCompany { get; set; }
    public bool AlreadyInCompany { get; set; }
}

public class RoleOptionDto
{
    public int Id { get; set; }
    public string? RoleName { get; set; }
    public string? FarsiName { get; set; }
}
