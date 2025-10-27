namespace EcommerceUpsa.DTOs;

public record ProductDto(Guid Id, Guid CompanyId, string Name, string? Description,
    decimal Price, int Stock, string? ImageUrl, bool Active, DateTime CreatedAt);

public record ProductCreateDto(string Name, string? Description, decimal Price, int Stock, string? ImageUrl);
public record ProductUpdateDto(string? Name, string? Description, decimal? Price, int? Stock, string? ImageUrl, bool? Active);
public record PagedProductsResponse(IReadOnlyList<ProductDto> Items, int Total);