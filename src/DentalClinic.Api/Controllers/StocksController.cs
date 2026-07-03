using System.Security.Claims;
using DentalClinic.Api.Data;
using DentalClinic.Api.Models;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

/// <summary>Inventory of consumable dental supplies, with a stock-adjustment audit trail.</summary>
[ApiController]
[Authorize]
[Route("api/stock")]
public class StocksController(ClinicDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<StockItemDto>>> List([FromQuery] bool lowStockOnly = false)
    {
        var items = await db.StockItems.AsNoTracking().OrderBy(s => s.Name).Select(ToDto).ToListAsync();
        return lowStockOnly ? items.Where(i => i.IsLowStock).ToList() : items;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<StockItemDto>> Get(int id)
    {
        var s = await db.StockItems.AsNoTracking().Where(s => s.Id == id).Select(ToDto).SingleOrDefaultAsync();
        return s is null ? NotFound() : s;
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<StockItemDto>> Create(CreateStockItemRequest request)
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var item = new StockItem
        {
            Name = request.Name.Trim(),
            Sku = string.IsNullOrWhiteSpace(request.Sku) ? null : request.Sku.Trim(),
            Unit = request.Unit,
            ReorderThreshold = request.ReorderThreshold,
            UnitCost = request.UnitCost,
            Supplier = request.Supplier,
            QuantityOnHand = request.InitialQuantity
        };
        if (request.InitialQuantity != 0)
        {
            item.Adjustments.Add(new StockAdjustment
            {
                Date = DateTime.Now,
                QuantityChange = request.InitialQuantity,
                Reason = "Initial stock",
                AdjustedByUserId = userId
            });
        }
        db.StockItems.Add(item);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = item.Id }, await Get(item.Id));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<StockItemDto>> Update(int id, UpdateStockItemRequest request)
    {
        var item = await db.StockItems.FindAsync(id);
        if (item is null) return NotFound();
        item.Name = request.Name.Trim();
        item.Sku = string.IsNullOrWhiteSpace(request.Sku) ? null : request.Sku.Trim();
        item.Unit = request.Unit;
        item.ReorderThreshold = request.ReorderThreshold;
        item.UnitCost = request.UnitCost;
        item.Supplier = request.Supplier;
        await db.SaveChangesAsync();
        return await Get(id);
    }

    [HttpPost("{id:int}/adjust")]
    [Authorize(Roles = "Admin,Dentist,Hygienist")]
    public async Task<ActionResult<StockItemDto>> Adjust(int id, AdjustStockRequest request)
    {
        if (request.QuantityChange == 0)
            return BadRequest(new { message = "Quantity change cannot be zero" });

        var item = await db.StockItems.FindAsync(id);
        if (item is null) return NotFound();
        if (item.QuantityOnHand + request.QuantityChange < 0)
            return BadRequest(new { message = "Adjustment would result in negative stock" });

        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        item.QuantityOnHand += request.QuantityChange;
        db.StockAdjustments.Add(new StockAdjustment
        {
            StockItemId = id,
            Date = DateTime.Now,
            QuantityChange = request.QuantityChange,
            Reason = request.Reason,
            AdjustedByUserId = userId
        });
        await db.SaveChangesAsync();
        return await Get(id);
    }

    [HttpGet("{id:int}/adjustments")]
    public async Task<ActionResult<List<StockAdjustmentDto>>> Adjustments(int id)
    {
        if (!await db.StockItems.AnyAsync(s => s.Id == id)) return NotFound();
        return await db.StockAdjustments.AsNoTracking()
            .Where(a => a.StockItemId == id)
            .OrderByDescending(a => a.Date)
            .Select(a => new StockAdjustmentDto
            {
                Id = a.Id,
                Date = a.Date,
                QuantityChange = a.QuantityChange,
                Reason = a.Reason,
                AdjustedByName = a.AdjustedBy.FullName
            })
            .ToListAsync();
    }

    private static readonly System.Linq.Expressions.Expression<Func<StockItem, StockItemDto>> ToDto =
        s => new StockItemDto
        {
            Id = s.Id,
            Name = s.Name,
            Sku = s.Sku,
            Unit = s.Unit,
            QuantityOnHand = s.QuantityOnHand,
            ReorderThreshold = s.ReorderThreshold,
            UnitCost = s.UnitCost,
            Supplier = s.Supplier
        };
}
