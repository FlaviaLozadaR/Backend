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
public class CartController : ControllerBase
{
    private readonly AppDbContext _db;
    public CartController(AppDbContext db) => _db = db;
    private Guid Me => Guid.Parse(User.FindFirstValue("sub")!);

    private async Task<Domain.Entities.Cart> GetOrCreateCart()
    {
        var cart = await _db.Carts.Include(c => c.Items).FirstOrDefaultAsync(c => c.UserId == Me);
        if (cart is null)
        {
            cart = new Domain.Entities.Cart { UserId = Me };
            _db.Carts.Add(cart);
            await _db.SaveChangesAsync();
        }
        return cart;
    }

    [HttpGet]
    public async Task<ActionResult<CartDto>> Get()
    {
        var cart = await _db.Carts.Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == Me);

        if (cart is null) return new CartDto(Array.Empty<CartItemDto>(), 0);

        var items = cart.Items.Select(i =>
            new CartItemDto(i.ProductId, i.Product.Name, i.UnitPriceSnapshot, i.Quantity, i.UnitPriceSnapshot * i.Quantity)).ToList();

        var total = items.Sum(x => x.Subtotal);
        return new CartDto(items, total);
    }

    [HttpPost("items")]
    public async Task<ActionResult> AddItem(CartItemRequest req)
    {
        if (req.Quantity <= 0) return BadRequest("Cantidad inválida.");

        var p = await _db.Products.FirstOrDefaultAsync(x => x.Id == req.ProductId && x.Active);
        if (p is null) return NotFound("Producto no encontrado.");

        var cart = await GetOrCreateCart();
        var item = await _db.CartItems.FindAsync(cart.Id, p.Id);

        if (item is null)
        {
            _db.CartItems.Add(new Domain.Entities.CartItem
            {
                CartId = cart.Id,
                ProductId = p.Id,
                Quantity = req.Quantity,
                UnitPriceSnapshot = p.Price
            });
        }
        else
        {
            item.Quantity += req.Quantity;
        }

        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpPatch("items/{productId:guid}")]
    public async Task<ActionResult> UpdateQty(Guid productId, [FromBody] CartItemRequest req)
    {
        var cart = await GetOrCreateCart();
        var item = await _db.CartItems.FindAsync(cart.Id, productId);
        if (item is null) return NotFound();

        if (req.Quantity <= 0)
            _db.CartItems.Remove(item);
        else
            item.Quantity = req.Quantity;

        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("items/{productId:guid}")]
    public async Task<ActionResult> Remove(Guid productId)
    {
        var cart = await GetOrCreateCart();
        var item = await _db.CartItems.FindAsync(cart.Id, productId);
        if (item is null) return NoContent();

        _db.CartItems.Remove(item);
        cart.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return NoContent();
    }
}
