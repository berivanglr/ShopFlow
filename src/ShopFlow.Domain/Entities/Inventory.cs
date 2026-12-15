using ShopFlow.Domain.Common;
using ShopFlow.Domain.Enums;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class Inventory : BaseEntity
{
    public Guid ProductId { get; private set; }
    public Product Product { get; private set; } = null!;

    public int QuantityOnHand { get; private set; }
    public int ReservedQuantity { get; private set; }
    public int CriticalThreshold { get; private set; }

    // Optimistic Concurrency Kilidi (Aynı anda iki kişi son ürünü alamasın)
    public byte[] RowVersion { get; private set; } = [];

    private readonly List<StockMovement> _movements = [];
    public IReadOnlyCollection<StockMovement> Movements => _movements.AsReadOnly();

    // Satılabilir net stok
    public int AvailableQuantity => QuantityOnHand - ReservedQuantity;
    public bool IsLowStock() => AvailableQuantity <= CriticalThreshold;

    private Inventory() { }

    public Inventory(Guid productId, int initialQuantity = 0, int criticalThreshold = 5)
    {
        if (productId == Guid.Empty)
            throw new DomainException("Geçerli bir ürün ID belirtilmelidir.", "INVALID_PRODUCT_ID");

        if (initialQuantity < 0)
            throw new DomainException("Başlangıç stoku negatif olamaz.", "INVALID_INITIAL_STOCK");

        UpdateCriticalThreshold(criticalThreshold);
        ProductId = productId;
        QuantityOnHand = initialQuantity;

        if (initialQuantity > 0)
        {
            _movements.Add(new StockMovement(
                Id,
                StockMovementType.StockIn,
                initialQuantity,
                QuantityOnHand,
                "Başlangıç stoku"));
        }
    }

    public void AddStock(int quantity, string reason = "Depo stok girişi", Guid? referenceId = null)
    {
        if (quantity <= 0)
            throw new DomainException("Eklenecek stok miktarı sıfırdan büyük olmalıdır.", "INVALID_STOCK_QUANTITY");

        QuantityOnHand += quantity;
        _movements.Add(new StockMovement(Id, StockMovementType.StockIn, quantity, QuantityOnHand, reason, referenceId));
    }

    public void DecreaseStockForSale(int quantity, Guid orderId, string reason = "Sipariş satışı")
    {
        if (quantity <= 0)
            throw new DomainException("Düşülecek stok miktarı sıfırdan büyük olmalıdır.", "INVALID_STOCK_QUANTITY");

        if (AvailableQuantity < quantity)
            throw new DomainException(
                $"Yetersiz stok. Mevcut satılabilir stok: {AvailableQuantity}, istenen: {quantity}.",
                "INSUFFICIENT_STOCK");

        QuantityOnHand -= quantity;
        _movements.Add(new StockMovement(Id, StockMovementType.Sale, -quantity, QuantityOnHand, reason, orderId));
    }

    public void RestoreStockFromCancellation(int quantity, Guid orderId, string reason = "Sipariş iptali / iade")
    {
        if (quantity <= 0)
            throw new DomainException("İade edilecek stok miktarı sıfırdan büyük olmalıdır.", "INVALID_STOCK_QUANTITY");

        QuantityOnHand += quantity;
        _movements.Add(new StockMovement(Id, StockMovementType.Return, quantity, QuantityOnHand, reason, orderId));
    }

    public void AdjustStock(int newQuantity, string reason)
    {
        if (newQuantity < ReservedQuantity)
            throw new DomainException("Yeni stok miktarı rezerve edilen miktardan az olamaz.", "INVALID_STOCK_ADJUSTMENT");

        var difference = newQuantity - QuantityOnHand;
        if (difference == 0) return;

        QuantityOnHand = newQuantity;
        _movements.Add(new StockMovement(Id, StockMovementType.Adjustment, difference, QuantityOnHand, reason));
    }

    public void UpdateCriticalThreshold(int criticalThreshold)
    {
        if (criticalThreshold < 0)
            throw new DomainException("Kritik stok eşiği negatif olamaz.", "INVALID_CRITICAL_THRESHOLD");

        CriticalThreshold = criticalThreshold;
    }
}