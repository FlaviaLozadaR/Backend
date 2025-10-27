namespace EcommerceUpsa.DTOs;

public record CompanyDto(Guid Id, string Name, string NIT, string? LogoUrl, bool Active, DateTime CreatedAt);
public record CompanyCreateDto(string Name, string NIT, string? LogoUrl);
public record CompanyUpdateDto(string? Name, string? NIT, string? LogoUrl, bool? Active);
public record PagedCompaniesResponse(IReadOnlyList<CompanyDto> Items, int Total);
public record CreateCompanyUserRequest(string Email, string Password, Guid CompanyId);