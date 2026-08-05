namespace pool.Models.Dtos.Admin;

public class BotAttendanceStatusDto
{
    public bool Found { get; set; }
    public int? UserId { get; set; }
    public string? FullName { get; set; }
    public List<BotAttendanceClassDto> Classes { get; set; } = [];
    public string Message { get; set; } = "";
}

public class BotAttendanceClassDto
{
    public int UserCompanyServiceId { get; set; }
    public string ServiceName { get; set; } = "";
    public List<BotAttendanceDayDto> Days { get; set; } = [];
}

public class BotAttendanceDayDto
{
    public string DateJalali { get; set; } = "";
    public bool IsAttended { get; set; }
    public string StatusFarsi => IsAttended ? "حاضر" : "غایب";
}
