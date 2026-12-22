namespace pool.Models.Dtos.Admin;

public class RoleListItemDto
{
    public int Id { get; set; }
    public string? FarsiName { get; set; }
    public int UsersCount { get; set; }
    public bool IsActive { get; set; }
}

public class RoleCreateDto
{
    public string FarsiName { get; set; } = string.Empty;
}

public class RoleUpdateDto
{
    public int Id { get; set; }
    public string FarsiName { get; set; } = string.Empty;
}

public class RoleDeleteDto
{
    public int Id { get; set; }
}
