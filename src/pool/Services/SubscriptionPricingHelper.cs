using pool.Models;

namespace pool.Services;

public static class SubscriptionPricingHelper
{
    public static decimal CalcCatalogOriginal(SubscriptionItemType type, int quantity, SubscriptionBasePricing basePricing)
    {
        var qty = Math.Max(1, quantity);
        return type switch
        {
            SubscriptionItemType.Daily => basePricing.MembershipUnitPrice * qty,
            SubscriptionItemType.Sms => basePricing.SmsUnitPrice * qty,
            SubscriptionItemType.Chat => basePricing.ChatUnitPricePerDay * qty,
            SubscriptionItemType.Bot => basePricing.BotUnitPrice * qty,
            _ => 0
        };
    }

    public static decimal ApplyDiscount(decimal original, SubscriptionDiscountType discountType, decimal discountValue)
    {
        if (original <= 0)
            return 0;

        return discountType switch
        {
            SubscriptionDiscountType.Percent => Math.Max(0, original - original * discountValue / 100m),
            SubscriptionDiscountType.FixedAmount => Math.Max(0, original - discountValue),
            _ => original
        };
    }

    public static void ApplyCatalogBenefits(SubscriptionCatalogItem item, SubscriptionBasePricing basePricing)
    {
        var qty = Math.Max(1, item.Quantity);
        item.Quantity = qty;

        switch (item.ItemType)
        {
            case SubscriptionItemType.Daily:
                item.MembershipCredit = basePricing.MembershipUnitCredit * qty;
                item.SmsQuantity = 0;
                item.EnablesChat = false;
                item.EnablesBot = false;
                break;
            case SubscriptionItemType.Sms:
                item.SmsQuantity = qty;
                item.MembershipCredit = 0;
                item.EnablesChat = false;
                item.EnablesBot = false;
                break;
            case SubscriptionItemType.Chat:
                item.EnablesChat = true;
                item.EnablesBot = false;
                item.MembershipCredit = 0;
                item.SmsQuantity = 0;
                break;
            case SubscriptionItemType.Bot:
                item.EnablesBot = true;
                item.EnablesChat = false;
                item.MembershipCredit = 0;
                item.SmsQuantity = 0;
                break;
        }
    }

    public static decimal CalcPackageLineOriginal(SubscriptionCatalogItem catalogItem, int lineQuantity, SubscriptionBasePricing basePricing)
        => CalcLineOriginal(catalogItem.ItemType, lineQuantity, basePricing);

    public static decimal CalcLineOriginal(SubscriptionItemType type, int lineQuantity, SubscriptionBasePricing basePricing)
        => CalcCatalogOriginal(type, lineQuantity, basePricing);

    public static (decimal MembershipCredit, int SmsQuantity, bool EnablesChat, bool EnablesBot) CalcPackageLineBenefits(
        SubscriptionCatalogItem catalogItem,
        int lineQuantity,
        SubscriptionBasePricing basePricing)
        => CalcLineBenefits(catalogItem.ItemType, lineQuantity, basePricing);

    public static (decimal MembershipCredit, int SmsQuantity, bool EnablesChat, bool EnablesBot) CalcLineBenefits(
        SubscriptionItemType type,
        int lineQuantity,
        SubscriptionBasePricing basePricing)
    {
        var qty = Math.Max(1, lineQuantity);
        return type switch
        {
            SubscriptionItemType.Daily => (basePricing.MembershipUnitCredit * qty, 0, false, false),
            SubscriptionItemType.Sms => (0, qty, false, false),
            SubscriptionItemType.Chat => (0, 0, true, false),
            SubscriptionItemType.Bot => (0, 0, false, true),
            _ => (0, 0, false, false)
        };
    }

    public static string QuantityLabel(SubscriptionItemType type) => type switch
    {
        SubscriptionItemType.Daily => "تعداد واحد عضویت",
        SubscriptionItemType.Sms => "تعداد پیامک",
        SubscriptionItemType.Chat => "تعداد روز",
        SubscriptionItemType.Bot => "تعداد فعال‌سازی",
        _ => "تعداد"
    };

    public static string DiscountTypeName(SubscriptionDiscountType type) => type switch
    {
        SubscriptionDiscountType.Percent => "درصدی",
        SubscriptionDiscountType.FixedAmount => "مبلغی",
        _ => "بدون تخفیف"
    };
}
