namespace CachingPOC.Core.Entities;

public abstract class BaseEntity
{
    public int Id { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public sealed class Category : BaseEntity
{
    public string Name { get; set; } = default!;
    public string? Description { get; set; }
    public string Code { get; set; } = default!;

    public ICollection<Product> Products { get; set; } = [];
}

public sealed class Country : BaseEntity
{
    public string Name { get; set; } = default!;
    public string IsoCode2 { get; set; } = default!;
    public string IsoCode3 { get; set; } = default!;
    public string PhoneCode { get; set; } = default!;
}

public sealed class Currency : BaseEntity
{
    public string Name { get; set; } = default!;
    public string Code { get; set; } = default!;
    public string Symbol { get; set; } = default!;
}

public sealed class Product : BaseEntity
{
    public string Name { get; set; } = default!;
    public string Sku { get; set; } = default!;
    public decimal Price { get; set; }
    public int CategoryId { get; set; }

    public Category Category { get; set; } = default!;
}
