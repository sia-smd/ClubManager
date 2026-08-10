using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace pool.Models;

/// <summary>رجیستری توکن‌های ربات سامانه (سوپرادمین). فقط ردیف‌های IsEnabled برای باشگاه‌ها نمایش داده می‌شوند.</summary>
[Table("SystemBotSetting")]
public class SystemBotSetting
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    public bool IsEnabled { get; set; }

    /// <summary>1=Telegram, 2=Bale</summary>
    public int Platform { get; set; } = 2;

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = "ربات سامانه";

    [StringLength(80)]
    public string? Username { get; set; }

    [Required]
    [StringLength(300)]
    public string Token { get; set; } = "";

    public Guid? SocialBotId { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.Now;

    public int? UpdatedByUserId { get; set; }

    [ForeignKey(nameof(UpdatedByUserId))]
    public User? UpdatedByUser { get; set; }
}
