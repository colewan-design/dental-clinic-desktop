using DentalClinic.Api.Data;
using DentalClinic.Api.Models;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/patients")]
public class PatientsController(ClinicDbContext db) : ControllerBase
{
    private const int DefaultSearchTake = 100;
    private const int MaxTake = 200;

    [HttpGet]
    public async Task<ActionResult<List<PatientDto>>> Search([FromQuery] string? q, [FromQuery] int skip = 0, [FromQuery] int? take = null)
    {
        var query = db.Patients.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q))
        {
            string term = q.Trim().ToLower();
            query = query.Where(p =>
                (p.FirstName + " " + p.LastName).ToLower().Contains(term) ||
                (p.Phone ?? "").Contains(term) ||
                (p.Email ?? "").ToLower().Contains(term));
        }

        query = query.OrderBy(p => p.LastName).ThenBy(p => p.FirstName);

        if (skip > 0)
            query = query.Skip(skip);

        int? normalizedTake = take is null
            ? string.IsNullOrWhiteSpace(q) ? null : DefaultSearchTake
            : Math.Clamp(take.Value, 1, MaxTake);
        if (normalizedTake is not null)
            query = query.Take(normalizedTake.Value);

        return await query.Select(Projection).ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<PatientDto>> Get(int id)
    {
        var p = await db.Patients.AsNoTracking().SingleOrDefaultAsync(p => p.Id == id);
        return p is null ? NotFound() : ToDto(p);
    }

    [HttpPost]
    public async Task<ActionResult<PatientDto>> Create(PatientDto dto)
    {
        var p = new Patient();
        Apply(p, dto);
        db.Patients.Add(p);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = p.Id }, ToDto(p));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<PatientDto>> Update(int id, PatientDto dto)
    {
        var p = await db.Patients.FindAsync(id);
        if (p is null) return NotFound();
        Apply(p, dto);
        await db.SaveChangesAsync();
        return ToDto(p);
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin,Dentist")]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await db.Patients.FindAsync(id);
        if (p is null) return NotFound();
        db.Patients.Remove(p);
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static void Apply(Patient p, PatientDto dto)
    {
        p.FirstName = dto.FirstName.Trim();
        p.LastName = dto.LastName.Trim();
        p.DateOfBirth = dto.DateOfBirth;
        p.Phone = dto.Phone;
        p.Email = dto.Email;
        p.Address = dto.Address;
        p.Allergies = dto.Allergies;
        p.MedicalNotes = dto.MedicalNotes;
        p.InsuranceProvider = dto.InsuranceProvider;
        p.InsuranceNumber = dto.InsuranceNumber;
    }

    private static readonly System.Linq.Expressions.Expression<Func<Patient, PatientDto>> Projection = p => new PatientDto
    {
        Id = p.Id,
        FirstName = p.FirstName,
        LastName = p.LastName,
        DateOfBirth = p.DateOfBirth,
        Phone = p.Phone,
        Email = p.Email,
        Address = p.Address,
        Allergies = p.Allergies,
        MedicalNotes = p.MedicalNotes,
        InsuranceProvider = p.InsuranceProvider,
        InsuranceNumber = p.InsuranceNumber
    };
    private static readonly Func<Patient, PatientDto> ToDtoFunc = Projection.Compile();

    private static PatientDto ToDto(Patient p) => ToDtoFunc(p);
}
