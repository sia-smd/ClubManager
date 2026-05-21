namespace pool.Models.Dtos.Admin;

public class TypeServiceDto
{
    public int Id { get; set; }
    public string? TypeServiceName { get; set; }
}

public class TypeServiceCreateDto
{
    public int Id { get; set; }
    public string TypeServiceName { get; set; } = string.Empty;
}

public class TypeServiceUpdateDto
{
    public int Id { get; set; }
    public string TypeServiceName { get; set; } = string.Empty;
}
