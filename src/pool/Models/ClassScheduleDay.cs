using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("ClassScheduleDay")]
public class ClassScheduleDay
{
    [Key]
    public int Id { get; set; }

    public int ClassScheduleId { get; set; }

    public int DayOfWeek { get; set; }

    [ForeignKey(nameof(ClassScheduleId))]
    [InverseProperty(nameof(ClassSchedule.Days))]
    public virtual ClassSchedule ClassSchedule { get; set; } = null!;
}
