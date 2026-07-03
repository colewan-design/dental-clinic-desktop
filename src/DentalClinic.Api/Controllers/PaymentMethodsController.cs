using DentalClinic.Api.Data;
using DentalClinic.Api.Models;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

/// <summary>Manageable list of accepted payment methods (Cash, Card, GCash, ...).</summary>
[ApiController]
[Authorize]
[Route("api/payment-methods")]
public class PaymentMethodsController(ClinicDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PaymentMethodDto>>> List([FromQuery] bool activeOnly = false)
    {
        var query = db.PaymentMethods.AsNoTracking();
        if (activeOnly) query = query.Where(m => m.IsActive);
        return await query.OrderBy(m => m.Name)
            .Select(m => new PaymentMethodDto { Id = m.Id, Name = m.Name, IsActive = m.IsActive })
            .ToListAsync();
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PaymentMethodDto>> Create(PaymentMethodDto dto)
    {
        var m = new PaymentMethod { Name = dto.Name.Trim(), IsActive = true };
        db.PaymentMethods.Add(m);
        await db.SaveChangesAsync();
        return new PaymentMethodDto { Id = m.Id, Name = m.Name, IsActive = m.IsActive };
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PaymentMethodDto>> Update(int id, PaymentMethodDto dto)
    {
        var m = await db.PaymentMethods.FindAsync(id);
        if (m is null) return NotFound();
        m.Name = dto.Name.Trim();
        m.IsActive = dto.IsActive;
        await db.SaveChangesAsync();
        return new PaymentMethodDto { Id = m.Id, Name = m.Name, IsActive = m.IsActive };
    }

    [HttpPut("{id:int}/deactivate")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Deactivate(int id)
    {
        var m = await db.PaymentMethods.FindAsync(id);
        if (m is null) return NotFound();
        m.IsActive = false;
        await db.SaveChangesAsync();
        return NoContent();
    }
}
