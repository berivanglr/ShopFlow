using System.Diagnostics.CodeAnalysis;
using ShopFlow.Domain.Common;
using ShopFlow.Domain.Exceptions;

namespace ShopFlow.Domain.Entities;

public sealed class Review : BaseEntity
{
    public Guid ProductId { get; private set; }
    public Product Product { get; private set; } = null!;

    public Guid UserId { get; private set; }
    public int Rating { get; private set; }
    public string Comment { get; private set; }
    public bool IsApproved { get; private set; }

    private Review()
    {
        Comment = null!;
    }

    public Review(Guid productId, Guid userId, int rating, string comment)
    {
        if (productId == Guid.Empty)
            throw new DomainException("Geçerli bir ürün seçilmelidir.", "INVALID_PRODUCT_ID");

        if (userId == Guid.Empty)
            throw new DomainException("Geçerli bir kullanıcı ID belirtilmelidir.", "INVALID_USER_ID");

        ProductId = productId;
        UserId = userId;
        UpdateReview(rating, comment);
        IsApproved = false; // Yönetici onayı sonrası yayına alınır
    }

    [MemberNotNull(nameof(Comment))]
    public void UpdateReview(int rating, string comment)
    {
        if (rating < 1 || rating > 5)
            throw new DomainException("Puan 1 ile 5 arasında olmalıdır.", "INVALID_RATING");

        if (string.IsNullOrWhiteSpace(comment))
            throw new DomainException("Yorum metni boş olamaz.", "REVIEW_COMMENT_REQUIRED");

        Rating = rating;
        Comment = comment.Trim();
    }

    public void Approve() => IsApproved = true;
    public void Reject() => IsApproved = false;
}