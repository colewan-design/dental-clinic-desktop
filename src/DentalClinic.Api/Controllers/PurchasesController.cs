using System.Security.Claims;
using DentalClinic.Api.Data;
using DentalClinic.Api.Models;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

/// <summary>The clinic's own supplier expenses (supplies, equipment, utilities, maintenance).</summary>
[ApiController]
[Authorize]
[Route("api/purchases")]
public class PurchasesController(ClinicDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PurchaseDto>>> List(
        [FromQuery] DateTime? from, [FromQuery] DateTime? to, [FromQuery] PurchaseCategory? category)
    {
        var query = db.Purchases.AsNoTracking();
        if (from is not null) query = query.Where(p => p.PurchaseDate >= from);
        if (to is not null) query = query.Where(p => p.PurchaseDate < to);
        if (category is not null) query = query.Where(p => p.Category == category);

        return await query.OrderByDescending(p => p.PurchaseDate).Select(ToDto).ToListAsync();
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PurchaseDto>> Create(CreatePurchaseRequest request)
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var purchase = new Purchase
        {
            VendorName = request.VendorName.Trim(),
            Category = request.Category,
            Description = request.Description,
            Amount = request.Amount,
            PurchaseDate = request.PurchaseDate ?? DateTime.Now,
            ReferenceNumber = request.ReferenceNumber,
            RecordedByUserId = userId
        };
        db.Purchases.Add(purchase);
        await db.SaveChangesAsync();

        var dto = await db.Purchases.AsNoTracking().Where(p => p.Id == purchase.Id).Select(ToDto).SingleAsync();
        return CreatedAtAction(nameof(List), dto);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await db.Purchases.FindAsync(id);
        if (p is null) return NotFound();
        db.Purchases.Remove(p);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static readonly System.Linq.Expressions.Expression<Func<Purchase, PurchaseDto>> ToDto =
        p => new PurchaseDto
        {
            Id = p.Id,
            VendorName = p.VendorName,
            Category = p.Category,
            Description = p.Description,
            Amount = p.Amount,
            PurchaseDate = p.PurchaseDate,
            ReferenceNumber = p.ReferenceNumber,
            RecordedByName = p.RecordedBy.FullName
        };
}
