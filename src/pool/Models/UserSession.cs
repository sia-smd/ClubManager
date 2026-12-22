using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("UserSession")]
public class UserSession
{
    [Key]
    public int Id { get; set; }

    public int UserCompanyServiceId { get; set; }

    public int SessionNumber { get; set; }

    public DateOnly? ScheduledDate { get; set; }

    public TimeSpan? StartTime { get; set; }

    public TimeSpan? EndTime { get; set; }

    public bool IsAttended { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime? AttendedAt { get; set; }

    public int? MarkedByUserId { get; set; }

    [ForeignKey(nameof(UserCompanyServiceId))]
    [InverseProperty(nameof(UserCompanyService.UserSessions))]
    public virtual UserCompanyService UserCompanyService { get; set; } = null!;

    [ForeignKey(nameof(MarkedByUserId))]
    public virtual User? MarkedByUser { get; set; }
}
