namespace EcommerceUpsa.DTOs;

public record OrderDto(Guid Id, DateTime CreatedAt, decimal Total, string Status);
public record OrderDetailDto(Guid Id, DateTime CreatedAt, decimal Total, string Status,
    IReadOnlyList<OrderItemDto> Items);
public record OrderItemDto(Guid ProductId, string Name, decimal UnitPrice, int Quantity, decimal Subtotal);