using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("ClassSchedule")]
public class ClassSchedule
{
    [Key]
    public int Id { get; set; }

    public int CompanyServiceId { get; set; }

    public TimeSpan StartTime { get; set; }

    public TimeSpan EndTime { get; set; }

    [ForeignKey(nameof(CompanyServiceId))]
    [InverseProperty(nameof(CompanyService.ClassSchedule))]
    public virtual CompanyService CompanyService { get; set; } = null!;

    [InverseProperty(nameof(ClassScheduleDay.ClassSchedule))]
    public virtual ICollection<ClassScheduleDay> Days { get; set; } = new List<ClassScheduleDay>();

    [InverseProperty(nameof(ClassTeacher.ClassSchedule))]
    public virtual ICollection<ClassTeacher> ClassTeachers { get; set; } = new List<ClassTeacher>();
}
