using System.Security.Claims;
using DentalClinic.Api.Data;
using DentalClinic.Api.Models;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

/// <summary>Internal support ticket log for clinic issues/requests.</summary>
[ApiController]
[Authorize]
[Route("api/support-tickets")]
public class SupportTicketsController(ClinicDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<SupportTicketDto>>> List(
        [FromQuery] SupportTicketStatus? status, [FromQuery] SupportTicketPriority? priority)
    {
        var query = db.SupportTickets.AsNoTracking();
        if (status is not null) query = query.Where(t => t.Status == status);
        if (priority is not null) query = query.Where(t => t.Priority == priority);
        return await query.OrderByDescending(t => t.CreatedDate).Select(Projection).ToListAsync();
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SupportTicketDto>> Get(int id)
    {
        var t = await db.SupportTickets.AsNoTracking().Where(t => t.Id == id).Select(Projection).SingleOrDefaultAsync();
        return t is null ? NotFound() : t;
    }

    [HttpPost]
    public async Task<ActionResult<SupportTicketDto>> Create(CreateSupportTicketRequest request)
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var ticket = new SupportTicket
        {
            Subject = request.Subject.Trim(),
            Description = request.Description,
            Priority = request.Priority,
            Status = SupportTicketStatus.Open,
            PatientId = request.PatientId,
            RaisedByUserId = userId,
            CreatedDate = DateTime.Now
        };
        db.SupportTickets.Add(ticket);
        await db.SaveChangesAsync();
        return CreatedAtAction(nameof(Get), new { id = ticket.Id }, await Get(ticket.Id));
    }

    [HttpPut("{id:int}/status")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<SupportTicketDto>> SetStatus(int id, UpdateSupportTicketStatusRequest request)
    {
        var ticket = await db.SupportTickets.FindAsync(id);
        if (ticket is null) return NotFound();
        ticket.Status = request.Status;
        ticket.AssignedToUserId = request.AssignedToUserId;
        if (request.Status is SupportTicketStatus.Resolved or SupportTicketStatus.Closed)
            ticket.ResolvedDate ??= DateTime.Now;
        else
            ticket.ResolvedDate = null;
        await db.SaveChangesAsync();
        return await Get(id);
    }

    private static readonly System.Linq.Expressions.Expression<Func<SupportTicket, SupportTicketDto>> Projection =
        t => new SupportTicketDto
        {
            Id = t.Id,
            Subject = t.Subject,
            Description = t.Description,
            Status = t.Status,
            Priority = t.Priority,
            PatientId = t.PatientId,
            PatientName = t.Patient == null ? null : t.Patient.FirstName + " " + t.Patient.LastName,
            RaisedByName = t.RaisedBy.FullName,
            AssignedToUserId = t.AssignedToUserId,
            AssignedToName = t.AssignedTo == null ? null : t.AssignedTo.FullName,
            CreatedDate = t.CreatedDate,
            ResolvedDate = t.ResolvedDate
        };
}
