using System.Security.Claims;
using EcommerceUpsa.DTOs;
using EcommerceUpsa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcommerceUpsa.Controllers;

[ApiController]
[Route("api/companies/me/products")]
[Authorize(Policy = "CompanyOnly")]
public class CompanyProductsController : ControllerBase
{
    private readonly AppDbContext _db;
    public CompanyProductsController(AppDbContext db) => _db = db;

    private Guid GetCompanyId() =>
        Guid.Parse(User.FindFirstValue("companyId")!);

    [HttpGet]
    public async Task<ActionResult<PagedProductsResponse>> GetMyProducts([FromQuery] string? query, [FromQuery] bool? active, [FromQuery] int page = 1, [FromQuery] int pageSize = 20)
    {
        var companyId = GetCompanyId();
        var q = _db.Products.Where(p => p.CompanyId == companyId);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim().ToLower();
            q = q.Where(p => p.Name.ToLower().Contains(term));
        }
        if (active.HasValue) q = q.Where(p => p.Active == active.Value);

        var total = await q.CountAsync();
        var items = await q.OrderByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new ProductDto(p.Id, p.CompanyId, p.Name, p.Description, p.Price, p.Stock, p.ImageUrl, p.Active, p.CreatedAt))
            .ToListAsync();

        return new PagedProductsResponse(items, total);
    }

    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(ProductCreateDto dto)
    {
        var companyId = GetCompanyId();
        var p = new EcommerceUpsa.Domain.Entities.Product
        {
            CompanyId = companyId,
            Name = dto.Name.Trim(),
            Description = dto.Description,
            Price = dto.Price < 0 ? 0 : dto.Price,
            Stock = Math.Max(0, dto.Stock),
            ImageUrl = dto.ImageUrl,
            Active = true
        };
        _db.Products.Add(p);
        await _db.SaveChangesAsync();

        return new ProductDto(p.Id, p.CompanyId, p.Name, p.Description, p.Price, p.Stock, p.ImageUrl, p.Active, p.CreatedAt);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductDto>> Get(Guid id)
    {
        var companyId = GetCompanyId();
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (p is null) return NotFound();
        return new ProductDto(p.Id, p.CompanyId, p.Name, p.Description, p.Price, p.Stock, p.ImageUrl, p.Active, p.CreatedAt);
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProductDto>> Update(Guid id, ProductUpdateDto dto)
    {
        var companyId = GetCompanyId();
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (p is null) return NotFound();

        if (dto.Name is not null) p.Name = dto.Name.Trim();
        if (dto.Description is not null) p.Description = dto.Description;
        if (dto.Price.HasValue) p.Price = Math.Max(0, dto.Price.Value);
        if (dto.Stock.HasValue) p.Stock = Math.Max(0, dto.Stock.Value);
        if (dto.ImageUrl is not null) p.ImageUrl = dto.ImageUrl;
        if (dto.Active.HasValue) p.Active = dto.Active.Value;

        await _db.SaveChangesAsync();
        return new ProductDto(p.Id, p.CompanyId, p.Name, p.Description, p.Price, p.Stock, p.ImageUrl, p.Active, p.CreatedAt);
    }

    [HttpPatch("{id:guid}/toggle-active")]
    public async Task<ActionResult<ProductDto>> ToggleActive(Guid id, [FromBody] dynamic body)
    {
        var companyId = GetCompanyId();
        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == id && x.CompanyId == companyId);
        if (p is null) return NotFound();

        bool active = body?.active ?? !p.Active;
        p.Active = active;
        await _db.SaveChangesAsync();

        return new ProductDto(p.Id, p.CompanyId, p.Name, p.Description, p.Price, p.Stock, p.ImageUrl, p.Active, p.CreatedAt);
    }
}
