using System.Security.Claims;
using DentalClinic.Api.Data;
using DentalClinic.Api.Models;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

/// <summary>Odontogram data: per-tooth current state and per-tooth treatment history.</summary>
[ApiController]
[Authorize]
[Route("api/patients/{patientId:int}/teeth")]
public class TeethController(ClinicDbContext db) : ControllerBase
{
    /// <summary>Chart for the whole mouth: one entry per tooth that has any record.
    /// Teeth not listed are implicitly healthy with no history.</summary>
    [HttpGet]
    public async Task<ActionResult<List<ToothRecordDto>>> GetChart(int patientId)
    {
        if (!await db.Patients.AnyAsync(p => p.Id == patientId)) return NotFound();

        return await db.ToothRecords.AsNoTracking()
            .Where(t => t.PatientId == patientId)
            .Select(t => new ToothRecordDto
            {
                ToothNumber = t.ToothNumber,
                Condition = t.Condition,
                HistoryCount = t.History.Count,
                LastTreated = t.History.Max(h => (DateTime?)h.Date)
            })
            .ToListAsync();
    }

    /// <summary>All past sessions recorded for one tooth, newest first.</summary>
    [HttpGet("{toothNumber:int}/history")]
    public async Task<ActionResult<List<ToothHistoryEntryDto>>> GetHistory(int patientId, int toothNumber)
    {
        if (!ToothNotation.IsValidFdi(toothNumber))
            return BadRequest(new { message = $"{toothNumber} is not a valid FDI tooth number" });
        if (!await db.Patients.AnyAsync(p => p.Id == patientId)) return NotFound();

        return await db.ToothHistoryEntries.AsNoTracking()
            .Where(h => h.ToothRecord.PatientId == patientId && h.ToothRecord.ToothNumber == toothNumber)
            .OrderByDescending(h => h.Date)
            .Select(h => new ToothHistoryEntryDto
            {
                Id = h.Id,
                ToothNumber = toothNumber,
                Date = h.Date,
                DentistName = h.Dentist.FullName,
                Procedure = h.Procedure,
                Surface = h.Surface,
                Notes = h.Notes,
                ConditionAfter = h.ConditionAfter
            })
            .ToListAsync();
    }

    /// <summary>Record a new session/procedure for a tooth; creates the tooth record if it's the first entry
    /// and updates the tooth's current condition.</summary>
    [HttpPost("{toothNumber:int}/history")]
    [Authorize(Roles = "Admin,Dentist,Hygienist")]
    public async Task<ActionResult<ToothHistoryEntryDto>> AddHistory(int patientId, int toothNumber, CreateToothHistoryRequest request)
    {
        if (!ToothNotation.IsValidFdi(toothNumber))
            return BadRequest(new { message = $"{toothNumber} is not a valid FDI tooth number" });
        if (!await db.Patients.AnyAsync(p => p.Id == patientId)) return NotFound();

        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var dentist = await db.Users.FindAsync(userId);
        if (dentist is null) return Unauthorized();

        var record = await db.ToothRecords
            .SingleOrDefaultAsync(t => t.PatientId == patientId && t.ToothNumber == toothNumber);
        if (record is null)
        {
            record = new ToothRecord { PatientId = patientId, ToothNumber = toothNumber };
            db.ToothRecords.Add(record);
        }

        var entry = new ToothHistoryEntry
        {
            ToothRecord = record,
            Date = request.Date ?? DateTime.Now,
            DentistId = userId,
            Procedure = request.Procedure,
            Surface = request.Surface,
            Notes = request.Notes,
            ConditionAfter = request.ConditionAfter
        };
        record.Condition = request.ConditionAfter;
        db.ToothHistoryEntries.Add(entry);
        await db.SaveChangesAsync();

        return new ToothHistoryEntryDto
        {
            Id = entry.Id,
            ToothNumber = toothNumber,
            Date = entry.Date,
            DentistName = dentist.FullName,
            Procedure = entry.Procedure,
            Surface = entry.Surface,
            Notes = entry.Notes,
            ConditionAfter = entry.ConditionAfter
        };
    }
}
