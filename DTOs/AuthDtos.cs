namespace EcommerceUpsa.DTOs;

public record RegisterClientRequest(string Email, string Password);
public record LoginRequest(string Email, string Password);
public record LoginResponse(string Token, int Role, Guid UserId, Guid? CompanyId);