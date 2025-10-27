using System.Security.Claims;
using EcommerceUpsa.DTOs;
using EcommerceUpsa.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EcommerceUpsa.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Policy = "ClientOnly")]
public class FavoritesController : ControllerBase
{
    private readonly AppDbContext _db;
    public FavoritesController(AppDbContext db) => _db = db;
    private Guid Me => Guid.Parse(User.FindFirstValue("sub")!);

    [HttpGet]
    public async Task<ActionResult<IEnumerable<FavoriteDto>>> Get()
    {
        var q = await _db.Favorites.Where(f => f.UserId == Me)
            .OrderByDescending(f => f.CreatedAt)
            .Select(f => new FavoriteDto(f.ProductId, f.CreatedAt))
            .ToListAsync();
        return q;
    }

    [HttpPost("{productId:guid}")]
    public async Task<ActionResult> Add(Guid productId)
    {
        var exists = await _db.Products.AnyAsync(p => p.Id == productId && p.Active);
        if (!exists) return NotFound("Producto no existe o inactivo.");

        var f = await _db.Favorites.FindAsync(Me, productId);
        if (f is not null) return NoContent();

        _db.Favorites.Add(new Domain.Entities.Favorite { UserId = Me, ProductId = productId });
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{productId:guid}")]
    public async Task<ActionResult> Remove(Guid productId)
    {
        var f = await _db.Favorites.FindAsync(Me, productId);
        if (f is null) return NoContent();
        _db.Favorites.Remove(f);
        await _db.SaveChangesAsync();
        return NoContent();
    }
}