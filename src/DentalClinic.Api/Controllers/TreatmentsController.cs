using DentalClinic.Api.Data;
using DentalClinic.Api.Models;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

/// <summary>Catalog of treatment types offered by the clinic, with pricing.</summary>
[ApiController]
[Authorize]
[Route("api/treatments")]
public class TreatmentsController(ClinicDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<TreatmentTypeDto>>> List([FromQuery] bool activeOnly = false)
    {
        var query = db.TreatmentTypes.AsNoTracking();
        if (activeOnly) query = query.Where(t => t.IsActive);
        return await query.OrderBy(t => t.Name).Select(ToDto).ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TreatmentTypeDto>> Get(int id)
    {
        var t = await db.TreatmentTypes.AsNoTracking().Where(t => t.Id == id).Select(ToDto).SingleOrDefaultAsync();
        return t is null ? NotFound() : t;
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Dentist")]
    public async Task<ActionResult<TreatmentTypeDto>> Create(TreatmentTypeDto dto)
    {
        var t = new TreatmentType();
        Apply(t, dto);
        db.TreatmentTypes.Add(t);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = t.Id }, await Get(t.Id));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin,Dentist")]
    public async Task<ActionResult<TreatmentTypeDto>> Update(int id, TreatmentTypeDto dto)
    {
        var t = await db.TreatmentTypes.FindAsync(id);
        if (t is null) return NotFound();
        Apply(t, dto);
        await db.SaveChangesAsync();
        return await Get(id);
    }

    [HttpPut("{id:int}/deactivate")]
    [Authorize(Roles = "Admin,Dentist")]
    public async Task<IActionResult> Deactivate(int id)
    {
        var t = await db.TreatmentTypes.FindAsync(id);
        if (t is null) return NotFound();
        t.IsActive = false;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static void Apply(TreatmentType t, TreatmentTypeDto dto)
    {
        t.Name = dto.Name.Trim();
        t.Description = dto.Description;
        t.Category = dto.Category;
        t.LinkedProcedure = dto.LinkedProcedure;
        t.DefaultPrice = dto.DefaultPrice;
        t.IsActive = dto.IsActive;
    }

    private static readonly System.Linq.Expressions.Expression<Func<TreatmentType, TreatmentTypeDto>> ToDto =
        t => new TreatmentTypeDto
        {
            Id = t.Id,
            Name = t.Name,
            Description = t.Description,
            Category = t.Category,
            LinkedProcedure = t.LinkedProcedure,
            DefaultPrice = t.DefaultPrice,
            IsActive = t.IsActive
        };
}
