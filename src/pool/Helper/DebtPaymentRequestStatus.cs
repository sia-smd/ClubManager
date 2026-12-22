namespace pool.Helper;

public static class DebtPaymentRequestStatus
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";

    public static string ToFarsi(string? status) => status switch
    {
        Pending => "در انتظار تأیید",
        Approved => "تأیید شده",
        Rejected => "رد شده",
        _ => status ?? "—"
    };
}
