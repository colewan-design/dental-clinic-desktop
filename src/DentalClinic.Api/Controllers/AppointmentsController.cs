using DentalClinic.Api.Data;
using DentalClinic.Api.Models;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/appointments")]
public class AppointmentsController(ClinicDbContext db) : ControllerBase
{
    private const int DefaultTake = 200;
    private const int MaxTake = 500;

    [HttpGet]
    public async Task<ActionResult<List<AppointmentDto>>> List(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int? patientId,
        [FromQuery] int skip = 0,
        [FromQuery] int take = DefaultTake)
    {
        var query = db.Appointments.AsNoTracking();
        if (from is not null) query = query.Where(a => a.Start >= from);
        if (to is not null) query = query.Where(a => a.Start < to);
        if (patientId is not null) query = query.Where(a => a.PatientId == patientId);

        return await query
            .OrderBy(a => a.Start)
            .Skip(Math.Max(skip, 0))
            .Take(Math.Clamp(take, 1, MaxTake))
            .Select(Projection)
            .ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<AppointmentDto>> Create(CreateAppointmentRequest request)
    {
        if (request.End <= request.Start)
            return BadRequest(new { message = "End time must be after start time" });
        if (!await db.Patients.AnyAsync(p => p.Id == request.PatientId))
            return BadRequest(new { message = "Unknown patient" });
        var dentist = await db.Users.SingleOrDefaultAsync(u => u.Id == request.DentistId && u.Role == UserRole.Dentist);
        if (dentist is null)
            return BadRequest(new { message = "Unknown dentist" });

        bool overlaps = await db.Appointments.AnyAsync(a =>
            a.DentistId == request.DentistId &&
            a.Status == AppointmentStatus.Scheduled &&
            a.Start < request.End && request.Start < a.End);
        if (overlaps)
            return Conflict(new { message = $"{dentist.FullName} already has an appointment in that time slot" });

        var appt = new Appointment
        {
            PatientId = request.PatientId,
            DentistId = request.DentistId,
            Start = request.Start,
            End = request.End,
            Reason = request.Reason,
            Status = AppointmentStatus.Scheduled
        };
        db.Appointments.Add(appt);
        await db.SaveChangesAsync();

        var saved = await db.Appointments.AsNoTracking()
            .Where(a => a.Id == appt.Id)
            .Select(Projection)
            .SingleAsync();
        return CreatedAtAction(nameof(List), new { patientId = saved.PatientId }, saved);
    }

    [HttpPut("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, [FromBody] AppointmentStatus status)
    {
        var appt = await db.Appointments.FindAsync(id);
        if (appt is null) return NotFound();
        appt.Status = status;
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Dentists that appointments can be booked with.</summary>
    [HttpGet("dentists")]
    public async Task<ActionResult<List<UserDto>>> Dentists() =>
        await db.Users.AsNoTracking()
            .Where(u => u.Role == UserRole.Dentist)
            .OrderBy(u => u.FullName)
            .Select(u => new UserDto { Id = u.Id, Username = u.Username, FullName = u.FullName, Role = u.Role })
            .ToListAsync();

    // Expression (not a method) so EF Core translates the Patient/Dentist joins into SQL.
    private static readonly System.Linq.Expressions.Expression<Func<Appointment, AppointmentDto>> Projection =
        a => new AppointmentDto
        {
            Id = a.Id,
            PatientId = a.PatientId,
            PatientName = a.Patient.FirstName + " " + a.Patient.LastName,
            DentistId = a.DentistId,
            DentistName = a.Dentist.FullName,
            Start = a.Start,
            End = a.End,
            Reason = a.Reason,
            Status = a.Status
        };
}
