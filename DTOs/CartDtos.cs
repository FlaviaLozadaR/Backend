namespace EcommerceUpsa.DTOs;

public record CartItemRequest(Guid ProductId, int Quantity);
public record CartItemDto(Guid ProductId, string Name, decimal UnitPrice, int Quantity, decimal Subtotal);
public record CartDto(IReadOnlyList<CartItemDto> Items, decimal Total);