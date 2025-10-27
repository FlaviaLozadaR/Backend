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
[Route("api/[controller]")]                 // -> /api/Admin/...
[Authorize(Roles = "0")]                   // 🔐 exige rol Admin (0) directamente
public class AdminController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher _hasher;

    public AdminController(AppDbContext db, PasswordHasher hasher)
    {
        _db = db;
        _hasher = hasher;
    }

    // GET /api/Admin/companies?query=&page=&pageSize=
    [HttpGet("companies")]
    public async Task<ActionResult<PagedCompaniesResponse>> GetCompanies(
        [FromQuery] string? query,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (page <= 0) page = 1;
        if (pageSize <= 0) pageSize = 20;

        var q = _db.Companies.AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLower();
            q = q.Where(c => c.Name.ToLower().Contains(term) || c.NIT.ToLower().Contains(term));
        }

        var total = await q.CountAsync();

        var items = await q
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(c => new CompanyDto(c.Id, c.Name, c.NIT, c.LogoUrl, c.Active, c.CreatedAt))
            .ToListAsync();

        return new PagedCompaniesResponse(items, total);
    }

    // POST /api/Admin/companies
    [HttpPost("companies")]
    public async Task<ActionResult<CompanyDto>> CreateCompany([FromBody] CompanyCreateDto dto)
    {
        if (dto is null) return BadRequest("Cuerpo vacío.");
        if (string.IsNullOrWhiteSpace(dto.Name)) return BadRequest("El nombre es obligatorio.");
        if (string.IsNullOrWhiteSpace(dto.NIT))  return BadRequest("El NIT es obligatorio.");

        var nit = dto.NIT.Trim();
        var exists = await _db.Companies.AnyAsync(c => c.NIT == nit);
        if (exists) return Conflict("NIT ya registrado.");

        var c = new Company
        {
            Name = dto.Name.Trim(),
            NIT = nit,
            LogoUrl = dto.LogoUrl,
            Active = true,
            CreatedAt = DateTime.UtcNow
        };

        _db.Companies.Add(c);
        await _db.SaveChangesAsync();

        var result = new CompanyDto(c.Id, c.Name, c.NIT, c.LogoUrl, c.Active, c.CreatedAt);
        return CreatedAtAction(nameof(GetCompany), new { id = c.Id }, result);
    }

    // GET /api/Admin/companies/{id}
    [HttpGet("companies/{id:guid}")]
    public async Task<ActionResult<CompanyDto>> GetCompany(Guid id)
    {
        var c = await _db.Companies.FindAsync(id);
        if (c is null) return NotFound("Empresa no encontrada.");

        return new CompanyDto(c.Id, c.Name, c.NIT, c.LogoUrl, c.Active, c.CreatedAt);
    }

    // PUT /api/Admin/companies/{id}
    [HttpPut("companies/{id:guid}")]
    public async Task<ActionResult<CompanyDto>> UpdateCompany(Guid id, [FromBody] CompanyUpdateDto dto)
    {
        var c = await _db.Companies.FindAsync(id);
        if (c is null) return NotFound("Empresa no encontrada.");

        if (dto.Name is not null)    c.Name = dto.Name.Trim();
        if (dto.NIT is not null)     c.NIT = dto.NIT.Trim();
        if (dto.LogoUrl is not null) c.LogoUrl = dto.LogoUrl;
        if (dto.Active.HasValue)     c.Active = dto.Active.Value;

        await _db.SaveChangesAsync();

        return new CompanyDto(c.Id, c.Name, c.NIT, c.LogoUrl, c.Active, c.CreatedAt);
    }

    // POST /api/Admin/company-users
    [HttpPost("company-users")]
    public async Task<ActionResult<object>> CreateCompanyUser([FromBody] CreateCompanyUserRequest req)
    {
        if (req is null) return BadRequest("Cuerpo vacío.");
        if (string.IsNullOrWhiteSpace(req.Email))    return BadRequest("Email es obligatorio.");
        if (string.IsNullOrWhiteSpace(req.Password)) return BadRequest("Password es obligatorio.");
        if (req.CompanyId == Guid.Empty)             return BadRequest("CompanyId inválido.");

        var company = await _db.Companies.FindAsync(req.CompanyId);
        if (company is null) return BadRequest("Empresa no existe.");

        var email = req.Email.Trim().ToLowerInvariant();
        if (await _db.Users.AnyAsync(u => u.Email == email))
            return Conflict("Email ya está en uso.");

        var user = new User
        {
            Email = email,
            PasswordHash = _hasher.Hash(req.Password),
            Role = Role.Company,
            CompanyId = company.Id,
            Active = true
        };

        _db.Users.Add(user);
        await _db.SaveChangesAsync();

        return Ok(new { user.Id, user.Email, Role = (int)user.Role, user.CompanyId });
    }
}
