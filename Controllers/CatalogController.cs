using EcommerceUpsa.DTOs;
using EcommerceUpsa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcommerceUpsa.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CatalogController : ControllerBase
{
    private readonly AppDbContext _db;
    public CatalogController(AppDbContext db) => _db = db;

    [HttpGet("companies")]
    [AllowAnonymous]
    public async Task<ActionResult<PagedCompaniesResponse>> Companies([FromQuery] string? query, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var q = _db.Companies.Where(c => c.Active);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLower();
            q = q.Where(c => c.Name.ToLower().Contains(term) || c.NIT.ToLower().Contains(term));
        }
        var total = await q.CountAsync();
        var items = await q.OrderBy(c => c.Name).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(c => new CompanyDto(c.Id, c.Name, c.NIT, c.LogoUrl, c.Active, c.CreatedAt))
            .ToListAsync();
        return new PagedCompaniesResponse(items, total);
    }

    [HttpGet("companies/{id:guid}/products")]
    [AllowAnonymous]
    public async Task<ActionResult<PagedProductsResponse>> CompanyProducts(Guid id, [FromQuery] string? query, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var exists = await _db.Companies.AnyAsync(c => c.Id == id && c.Active);
        if (!exists) return NotFound("Empresa no encontrada o inactiva.");

        var q = _db.Products.Where(p => p.CompanyId == id && p.Active);
        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLower();
            q = q.Where(p => p.Name.ToLower().Contains(term));
        }
        var total = await q.CountAsync();
        var items = await q.OrderBy(p => p.Name).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new ProductDto(p.Id, p.CompanyId, p.Name, p.Description, p.Price, p.Stock, p.ImageUrl, p.Active, p.CreatedAt))
            .ToListAsync();

        return new PagedProductsResponse(items, total);
    }

    [HttpGet("products/{id:guid}")]
    [AllowAnonymous]
    public async Task<ActionResult<ProductDto>> ProductDetail(Guid id)
    {
        var p = await _db.Products.Include(x => x.Company).FirstOrDefaultAsync(x => x.Id == id && x.Active && x.Company.Active);
        if (p is null) return NotFound();
        return new ProductDto(p.Id, p.CompanyId, p.Name, p.Description, p.Price, p.Stock, p.ImageUrl, p.Active, p.CreatedAt);
    }
}
