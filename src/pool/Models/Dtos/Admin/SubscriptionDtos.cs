using pool.Models;

namespace pool.Models.Dtos.Admin;

public class SubscriptionCatalogItemDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public SubscriptionItemType ItemType { get; set; }
    public string ItemTypeName { get; set; } = "";
    public int Quantity { get; set; }
    public string QuantityLabel { get; set; } = "";
    public SubscriptionDiscountType DiscountType { get; set; }
    public string DiscountTypeName { get; set; } = "";
    public decimal DiscountValue { get; set; }
    public decimal OriginalPrice { get; set; }
    public decimal Price { get; set; }
    public decimal MembershipCredit { get; set; }
    public int SmsQuantity { get; set; }
    public bool EnablesChat { get; set; }
    public bool EnablesBot { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
}

public class SubscriptionCatalogItemSaveDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public SubscriptionItemType ItemType { get; set; }
    public int Quantity { get; set; } = 1;
    public SubscriptionDiscountType DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
}

public class SubscriptionBasePricingDto
{
    public decimal MembershipUnitPrice { get; set; }
    public decimal MembershipUnitCredit { get; set; }
    public decimal SmsUnitPrice { get; set; }
    public decimal ChatUnitPricePerDay { get; set; }
    public decimal BotUnitPrice { get; set; }
}

public class SubscriptionBasePricingSaveDto
{
    public decimal MembershipUnitPrice { get; set; }
    public decimal MembershipUnitCredit { get; set; }
    public decimal SmsUnitPrice { get; set; }
    public decimal ChatUnitPricePerDay { get; set; }
    public decimal BotUnitPrice { get; set; }
}

public class SubscriptionPackageDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public bool IsActive { get; set; }
    public int SortOrder { get; set; }
    public List<SubscriptionPackageItemDto> Items { get; set; } = [];
}

public class SubscriptionPackageItemDto
{
    public int Id { get; set; }
    public int CatalogItemId { get; set; }
    public string CatalogItemName { get; set; } = "";
    public SubscriptionItemType ItemType { get; set; }
    public string ItemTypeName { get; set; } = "";
    public int Quantity { get; set; }
    public string QuantityLabel { get; set; } = "";
    public SubscriptionDiscountType DiscountType { get; set; }
    public string DiscountTypeName { get; set; } = "";
    public decimal DiscountValue { get; set; }
    public decimal OriginalPrice { get; set; }
    public decimal FinalPrice { get; set; }
}

public class SubscriptionPackageSaveDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; }
    public List<SubscriptionPackageItemSaveDto> Items { get; set; } = [];
}

public class SubscriptionPackageItemSaveDto
{
    public int CatalogItemId { get; set; }
    public SubscriptionItemType ItemType { get; set; }
    public int Quantity { get; set; } = 1;
    public SubscriptionDiscountType DiscountType { get; set; }
    public decimal DiscountValue { get; set; }
}

public class CompanySubscriptionStatusDto
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = "";
    public decimal MembershipBalance { get; set; }
    public decimal DailyDeductionRate { get; set; }
    public int SmsBalance { get; set; }
    public bool HasChat { get; set; }
    public bool HasBot { get; set; }
    public bool MembershipActive { get; set; }
    public List<MembershipDeductionDto> Deductions { get; set; } = [];
    public List<SmsLogDto> SmsLogs { get; set; } = [];
    public List<ChatPurchaseDto> ChatPurchases { get; set; } = [];
    public List<SubscriptionCatalogItemDto> CatalogItems { get; set; } = [];
    public List<SubscriptionPackageDto> Packages { get; set; } = [];
}

public class MembershipDeductionDto
{
    public int Id { get; set; }
    public decimal Amount { get; set; }
    public decimal BalanceAfter { get; set; }
    public string DeductionDate { get; set; } = "";
}

public class SmsLogDto
{
    public int Id { get; set; }
    public string? RecipientMobile { get; set; }
    public string? MessageBody { get; set; }
    public int SmsUnits { get; set; }
    public string SentAt { get; set; } = "";
    public string? SentByName { get; set; }
}

public class SmsHistoryFilterDto
{
    public string? Phone { get; set; }
    public string? Query { get; set; }
    public string? FromDate { get; set; }
    public string? ToDate { get; set; }
    public int? SentByUserId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class SmsHistoryResultDto
{
    public List<SmsLogDto> Items { get; set; } = [];
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int SmsBalance { get; set; }
    public List<LookupItemDto> Senders { get; set; } = [];
}

public class ChatPurchaseDto
{
    public int Id { get; set; }
    public string PurchasedAt { get; set; } = "";
    public decimal Amount { get; set; }
    public string Description { get; set; } = "";
    public string PurchaseType { get; set; } = "";
}

public class SendSmsRequestDto
{
    public List<int> UserIds { get; set; } = [];
    public string? RecipientMobile { get; set; }
    public string MessageBody { get; set; } = "";

    /// <summary>ارسال از کانال پیامک.</summary>
    public bool ChannelSms { get; set; } = true;

    /// <summary>ارسال از ربات بله.</summary>
    public bool ChannelBale { get; set; }

    /// <summary>اگر خالی باشد همه ربات‌های فعال.</summary>
    public List<Guid>? BotIds { get; set; }
}

public class BotChannelOptionDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string? Username { get; set; }
    public int Platform { get; set; }
}

public class SmsSearchRequestDto
{
    public string? Query { get; set; }
    public int Limit { get; set; } = 12;
}

public class SmsClassRecipientsRequestDto
{
    public int CompanyServiceId { get; set; }
}

public class SmsClassOptionDto
{
    public int CompanyServiceId { get; set; }
    public string ServiceName { get; set; } = "";
    public bool IsOpenAccess { get; set; }
    public int ActiveStudentCount { get; set; }
}

public class SmsRecipientDto
{
    public int UserId { get; set; }
    public string FullName { get; set; } = "";
    public string? Mobile { get; set; }
    public string RoleName { get; set; } = "";
}

public class SubscriptionPurchaseRequestDto
{
    public int? CatalogItemId { get; set; }
    public int? PackageId { get; set; }
}

public class SubscriptionPurchaseResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public CompanySubscriptionStatusDto? Status { get; set; }
}

public class SendSmsResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = "";
    public int SentCount { get; set; }
    public int SmsSentCount { get; set; }
    public int BotSentCount { get; set; }
    public List<NotifyChannelResultDto> Channels { get; set; } = [];
}

public class NotifyChannelResultDto
{
    /// <summary>sms | telegram | bale | bot</summary>
    public string Key { get; set; } = "";
    public string Title { get; set; } = "";
    public int Sent { get; set; }
    public int Skipped { get; set; }
    public int Failed { get; set; }
    public string Message { get; set; } = "";
}
