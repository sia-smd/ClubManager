using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using pool.Helper;

namespace pool.Models;

[Table("ChatSyncJob")]
public class ChatSyncJob
{
    [Key]
    public int Id { get; set; }

    [StringLength(50)]
    [Unicode(false)]
    public string JobType { get; set; } = null!;

    public int EntityId { get; set; }

    public int? CompanyId { get; set; }

    [StringLength(20)]
    [Unicode(false)]
    public string Status { get; set; } = ChatSyncJobStatus.Pending;

    public int AttemptCount { get; set; }

    [StringLength(1000)]
    public string? LastError { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime CreatedAt { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime UpdatedAt { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime? LastAttemptAt { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime? NextAttemptAt { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime? CompletedAt { get; set; }
}
