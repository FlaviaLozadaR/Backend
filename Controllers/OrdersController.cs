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
public class OrdersController : ControllerBase
{
    private readonly AppDbContext _db;
    public OrdersController(AppDbContext db) => _db = db;
    private Guid Me => Guid.Parse(User.FindFirstValue("sub")!);

    [HttpPost("checkout")]
    public async Task<ActionResult<OrderDto>> Checkout()
    {
        var cart = await _db.Carts.Include(c => c.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(c => c.UserId == Me);
        if (cart is null || !cart.Items.Any()) return BadRequest("Carrito vacío.");

        // calcular total y crear orden
        var items = cart.Items.Select(i => new
        {
            i.ProductId,
            i.Quantity,
            UnitPrice = i.UnitPriceSnapshot
        }).ToList();

        var total = items.Sum(x => x.UnitPrice * x.Quantity);

        var order = new Domain.Entities.Order
        {
            UserId = Me,
            Total = total,
            Status = "Paid",
            CreatedAt = DateTime.UtcNow,
            PaidAt = DateTime.UtcNow
        };
        _db.Orders.Add(order);
        await _db.SaveChangesAsync();

        foreach (var it in items)
        {
            _db.OrderItems.Add(new Domain.Entities.OrderItem
            {
                OrderId = order.Id,
                ProductId = it.ProductId,
                Quantity = it.Quantity,
                UnitPriceSnapshot = it.UnitPrice
            });
        }

        // limpiar carrito
        _db.CartItems.RemoveRange(cart.Items);
        cart.Items.Clear();
        cart.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return new OrderDto(order.Id, order.CreatedAt, order.Total, order.Status);
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<OrderDto>>> MyOrders()
    {
        var q = await _db.Orders.Where(o => o.UserId == Me)
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderDto(o.Id, o.CreatedAt, o.Total, o.Status))
            .ToListAsync();

        return q;
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderDetailDto>> Detail(Guid id)
    {
        var o = await _db.Orders.Include(x => x.Items).ThenInclude(i => i.Product)
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == Me);
        if (o is null) return NotFound();

        var items = o.Items.Select(i =>
            new OrderItemDto(i.ProductId, i.Product.Name, i.UnitPriceSnapshot, i.Quantity, i.UnitPriceSnapshot * i.Quantity)).ToList();

        return new OrderDetailDto(o.Id, o.CreatedAt, o.Total, o.Status, items);
    }
}
