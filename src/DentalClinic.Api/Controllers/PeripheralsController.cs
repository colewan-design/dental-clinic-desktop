using DentalClinic.Api.Data;
using DentalClinic.Api.Models;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

/// <summary>Clinic equipment/asset tracking (chairs, X-ray units, sterilizers, ...).</summary>
[ApiController]
[Authorize]
[Route("api/peripherals")]
public class PeripheralsController(ClinicDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PeripheralDto>>> List([FromQuery] PeripheralStatus? status)
    {
        var query = db.Peripherals.AsNoTracking();
        if (status is not null) query = query.Where(p => p.Status == status);
        return await query.OrderBy(p => p.Name).Select(ToDto).ToListAsync();
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PeripheralDto>> Create(PeripheralDto dto)
    {
        var p = new Peripheral();
        Apply(p, dto);
        db.Peripherals.Add(p);
        await db.SaveChangesAsync();
        return await db.Peripherals.AsNoTracking().Where(x => x.Id == p.Id).Select(ToDto).SingleAsync();
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<PeripheralDto>> Update(int id, PeripheralDto dto)
    {
        var p = await db.Peripherals.FindAsync(id);
        if (p is null) return NotFound();
        Apply(p, dto);
        await db.SaveChangesAsync();
        return await db.Peripherals.AsNoTracking().Where(x => x.Id == id).Select(ToDto).SingleAsync();
    }

    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Admin,Dentist")]
    public async Task<IActionResult> SetStatus(int id, [FromBody] PeripheralStatus status)
    {
        var p = await db.Peripherals.FindAsync(id);
        if (p is null) return NotFound();
        p.Status = status;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static void Apply(Peripheral p, PeripheralDto dto)
    {
        p.Name = dto.Name.Trim();
        p.SerialNumber = dto.SerialNumber;
        p.Location = dto.Location;
        p.Status = dto.Status;
        p.PurchaseDate = dto.PurchaseDate;
        p.LastMaintenanceDate = dto.LastMaintenanceDate;
        p.Notes = dto.Notes;
    }

    private static readonly System.Linq.Expressions.Expression<Func<Peripheral, PeripheralDto>> ToDto =
        p => new PeripheralDto
        {
            Id = p.Id,
            Name = p.Name,
            SerialNumber = p.SerialNumber,
            Location = p.Location,
            Status = p.Status,
            PurchaseDate = p.PurchaseDate,
            LastMaintenanceDate = p.LastMaintenanceDate,
            Notes = p.Notes
        };
}
