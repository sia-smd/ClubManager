using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

public enum CompanyBotMode : byte
{
    OwnToken = 1,
    System = 2,
    Custom = 3
}

public enum CompanyBotStatus : byte
{
    NotConfigured = 0,
    Active = 1,
    PendingCustom = 2,
    Rejected = 3
}

[Table("CompanyBotSetup")]
public class CompanyBotSetup
{
    [Key]
    public int CompanyId { get; set; }

    public CompanyBotMode Mode { get; set; }

    public CompanyBotStatus Status { get; set; } = CompanyBotStatus.NotConfigured;

    /// <summary>1=Telegram, 2=Bale</summary>
    public int Platform { get; set; } = 2;

    [StringLength(100)]
    public string? DisplayName { get; set; }

    [StringLength(80)]
    public string? Username { get; set; }

    public Guid? SocialBotId { get; set; }

    [StringLength(500)]
    public string? RequestNote { get; set; }

    public DateTime? RequestedAt { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public int? ResolvedByUserId { get; set; }

    [StringLength(500)]
    public string? AdminNote { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    [ForeignKey(nameof(CompanyId))]
    public Company? Company { get; set; }

    [ForeignKey(nameof(ResolvedByUserId))]
    public User? ResolvedByUser { get; set; }
}
