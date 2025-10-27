using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EcommerceUpsa.Domain.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EcommerceUpsa.Infrastructure.Security;

public class JwtService
{
    private readonly JwtOptions _options;
    public JwtService(IOptions<JwtOptions> options) => _options = options.Value;

    public string Create(User u)
    {
        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, u.Id.ToString()),
            // 👇 ambas variantes de rol
            new("role", ((int)u.Role).ToString()),
            new(ClaimTypes.Role, ((int)u.Role).ToString())
        };

        if (u.CompanyId.HasValue)
            claims.Add(new Claim("companyId", u.CompanyId.Value.ToString()));

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.Secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(12),
            signingCredentials: creds);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}