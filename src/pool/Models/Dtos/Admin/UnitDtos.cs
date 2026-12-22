namespace pool.Models.Dtos.Admin;

public class UnitListItemDto
{
    public int Id { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public int? ParentId { get; set; }
    public string? ParentName { get; set; }
    public bool IsActive { get; set; }
    public int UsersCount { get; set; }
}

public class UnitCreateDto
{
    public string UnitName { get; set; } = string.Empty;
    public int? ParentId { get; set; }
    public bool IsActive { get; set; } = true;
}

public class UnitUpdateDto
{
    public int Id { get; set; }
    public string UnitName { get; set; } = string.Empty;
    public int? ParentId { get; set; }
    public bool IsActive { get; set; } = true;
}

public class UnitDeleteDto
{
    public int Id { get; set; }
}
