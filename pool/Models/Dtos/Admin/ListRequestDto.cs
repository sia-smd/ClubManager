namespace pool.Models.Dtos.Admin;

public class ListRequestDto
{
    /// <summary>false = همه رکوردها (مدیر)، true = فقط فعال‌ها (کارمند)</summary>
    public bool ActiveOnly { get; set; }
}
