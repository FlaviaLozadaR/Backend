namespace EcommerceUpsa.Domain.Entities;

public class CartItem
{
    public Guid CartId { get; set; }
    public Guid ProductId { get; set; }

    public Cart Cart { get; set; } = null!;
    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }
    public decimal UnitPriceSnapshot { get; set; }
}