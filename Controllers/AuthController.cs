using System.Security.Claims;
using EcommerceUpsa.Domain.Entities;
using EcommerceUpsa.Domain.Enums;
using EcommerceUpsa.DTOs;
using EcommerceUpsa.Infrastructure.Persistence;
using EcommerceUpsa.Infrastructure.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcommerceUpsa.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher _hasher;
    private readonly JwtService _jwt;

    public AuthController(AppDbContext db, PasswordHasher hasher, JwtService jwt)
    {
        _db = db; _hasher = hasher; _jwt = jwt;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Register(RegisterClientRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Email) || string.IsNullOrWhiteSpace(req.Password))
            return BadRequest("Email y password requeridos.");

        if (await _db.Users.AnyAsync(u => u.Email == req.Email))
            return Conflict("Email ya registrado.");

        var user = new User
        {
            Email = req.Email.Trim().ToLowerInvariant(),
            PasswordHash = _hasher.Hash(req.Password),
            Role = Role.Client,
            Active = true
        };
        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        var token = _jwt.Create(user);
        return new LoginResponse(token, (int)user.Role, user.Id, user.CompanyId);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest req)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Email == email);
        if (user is null || !_hasher.Verify(req.Password, user.PasswordHash) || !user.Active)
            return Unauthorized("Credenciales inválidas o usuario inactivo.");

        var token = _jwt.Create(user);
        return new LoginResponse(token, (int)user.Role, user.Id, user.CompanyId);
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<object>> Me()
    {
        var userId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub")!);
        var u = await _db.Users.AsNoTracking().FirstAsync(x => x.Id == userId);
        return new
        {
            u.Id,
            u.Email,
            Role = (int)u.Role,
            u.CompanyId,
            u.Active
        };
    }
}
