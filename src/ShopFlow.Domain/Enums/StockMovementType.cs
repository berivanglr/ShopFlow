namespace ShopFlow.Domain.Enums;

public enum StockMovementType
{
    StockIn = 1,        // Tedarikçiden depoya giriş
    StockOut = 2,       // Manuel stok çıkışı (hasarlı/kayıp vb.)
    Sale = 3,           // Sipariş ile satış çıkışı
    Return = 4,         // Müşteri iadesi veya sipariş iptali ile geri giriş
    Adjustment = 5      // Sayım düzeltmesi
}