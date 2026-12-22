namespace StoreApp.Models
{
    public enum OrderStatus
    {
        Pending = 0,
        Confirmed = 1,
        Shipped = 2,
        Delivered = 3,
        Cancelled = 4
    }

    public static class OrderStatusExtensions
    {
        public static string ToTurkishLabel(this OrderStatus status) => status switch
        {
            OrderStatus.Pending => "Onay Bekliyor",
            OrderStatus.Confirmed => "Hazırlanıyor",
            OrderStatus.Shipped => "Kargoya Verildi",
            OrderStatus.Delivered => "Teslim Edildi",
            OrderStatus.Cancelled => "İptal Edildi",
            _ => status.ToString()
        };

        public static string ToBadgeClass(this OrderStatus status) => status switch
        {
            OrderStatus.Pending => "bg-warning-subtle text-warning-emphasis border border-warning-subtle",
            OrderStatus.Confirmed => "bg-info-subtle text-info-emphasis border border-info-subtle",
            OrderStatus.Shipped => "bg-primary-subtle text-primary-emphasis border border-primary-subtle",
            OrderStatus.Delivered => "bg-success-subtle text-success-emphasis border border-success-subtle",
            OrderStatus.Cancelled => "bg-danger-subtle text-danger-emphasis border border-danger-subtle",
            _ => "bg-secondary-subtle text-secondary-emphasis"
        };
    }
}
