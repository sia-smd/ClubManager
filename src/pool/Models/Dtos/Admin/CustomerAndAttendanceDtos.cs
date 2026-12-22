using pool.Helper;

namespace pool.Models.Dtos.Admin;

public class CustomerLookupRequestDto
{
    public string Mobile { get; set; } = string.Empty;
}

public class CustomerLookupResultDto
{
    public bool Found { get; set; }
    public int? UserId { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? Mobile { get; set; }
    public string? NationalId { get; set; }
    public string FullName => $"{FirstName} {LastName}".Trim();
}

public class CustomerCreateDto
{
    public string Mobile { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
}

public class ClassScheduleDto
{
    public int? Id { get; set; }
    public int CompanyServiceId { get; set; }
    public List<int> DaysOfWeek { get; set; } = [];
    public List<string> DaysOfWeekNames { get; set; } = [];
    public string DaysLabel { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public List<int> TeacherUserIds { get; set; } = [];
    public List<string> TeacherNames { get; set; } = [];
    public List<ClassTeacherItemDto> Teachers { get; set; } = [];
}

public class ClassTeacherItemDto
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public string StartDate { get; set; } = string.Empty;
    public string? EndDate { get; set; }
    public bool IsActive { get; set; }
    public int SessionsMarked { get; set; }
    public string? AddedAt { get; set; }
    public string? RemovedAt { get; set; }
}

public class ClassTeacherAssignDto
{
    public int UserId { get; set; }
    public string StartDate { get; set; } = string.Empty;
}

public class ClassTeacherAddRequestDto
{
    public int CompanyServiceId { get; set; }
    public int UserId { get; set; }
    public string StartDate { get; set; } = string.Empty;
}

public class ClassTeacherRemoveRequestDto
{
    public int ClassTeacherId { get; set; }
    public string? EndDate { get; set; }
}

public class ClassScheduleSaveDto
{
    public int CompanyServiceId { get; set; }
    public List<int> DaysOfWeek { get; set; } = [];
    public string StartTime { get; set; } = ClassScheduleDefaults.StartTimeText;
    public string EndTime { get; set; } = ClassScheduleDefaults.EndTimeText;
}

public class StaffOptionDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class TodayClassDto
{
    public int ClassScheduleId { get; set; }
    public int CompanyServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public string DaysLabel { get; set; } = string.Empty;
    public string StartTime { get; set; } = string.Empty;
    public string EndTime { get; set; } = string.Empty;
    public string Teachers { get; set; } = string.Empty;
    public int EnrolledCount { get; set; }
    public bool IsAttendanceOpen { get; set; }
    public string? StatusMessage { get; set; }
}

public class AttendanceStudentDto
{
    public int UserCompanyServiceId { get; set; }
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string? Mobile { get; set; }
    public int SessionsLeft { get; set; }
    public int? TodaySessionId { get; set; }
    public int? TodaySessionNumber { get; set; }
    public bool IsAttendedToday { get; set; }
}

public class AttendanceListRequestDto
{
    public int ClassScheduleId { get; set; }
    public string? Date { get; set; }
}

public class MarkAttendanceRequestDto
{
    public int UserCompanyServiceId { get; set; }
    public int? UserSessionId { get; set; }
    public bool Present { get; set; } = true;
}
