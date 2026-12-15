namespace ShopFlow.Domain.Enums;

public enum OrderStatus
{
    Pending = 1,        // Sipariş oluşturuldu, ödeme bekleniyor
    Paid = 2,           // Ödeme alındı
    Preparing = 3,      // Depoda hazırlanıyor
    Shipped = 4,        // Kargoya verildi
    Delivered = 5,      // Teslim edildi
    Cancelled = 6,      // İptal edildi
    Refunded = 7        // İade edildi
}