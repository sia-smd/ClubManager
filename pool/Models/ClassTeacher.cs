using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

[Table("ClassTeacher")]
public class ClassTeacher
{
    [Key]
    public int Id { get; set; }

    public int ClassScheduleId { get; set; }

    public int UserId { get; set; }

    public DateOnly StartDate { get; set; }

    public DateOnly? EndDate { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime AddedAt { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime? RemovedAt { get; set; }

    public int? AddedByUserId { get; set; }

    public int? RemovedByUserId { get; set; }

    [ForeignKey(nameof(ClassScheduleId))]
    [InverseProperty(nameof(ClassSchedule.ClassTeachers))]
    public virtual ClassSchedule ClassSchedule { get; set; } = null!;

    [ForeignKey(nameof(UserId))]
    public virtual User User { get; set; } = null!;

    [ForeignKey(nameof(AddedByUserId))]
    public virtual User? AddedByUser { get; set; }

    [ForeignKey(nameof(RemovedByUserId))]
    public virtual User? RemovedByUser { get; set; }

    [NotMapped]
    public bool IsActive => EndDate is null;
}
