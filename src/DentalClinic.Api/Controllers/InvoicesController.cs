using System.Security.Claims;
using DentalClinic.Api.Data;
using DentalClinic.Api.Models;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

/// <summary>Patient invoices ("Sales"): line items billed against treatments, plus the payments recorded against them.</summary>
[ApiController]
[Authorize]
[Route("api/invoices")]
public class InvoicesController(ClinicDbContext db) : ControllerBase
{
    private const int DefaultTake = 100;
    private const int MaxTake = 250;

    [HttpGet]
    public async Task<ActionResult<List<InvoiceDto>>> List(
        [FromQuery] int? patientId,
        [FromQuery] InvoiceStatus? status,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int skip = 0,
        [FromQuery] int take = DefaultTake)
    {
        var query = db.Invoices.AsNoTracking();
        if (patientId is not null) query = query.Where(i => i.PatientId == patientId);
        if (status is not null) query = query.Where(i => i.Status == status);
        if (from is not null) query = query.Where(i => i.IssuedDate >= from);
        if (to is not null) query = query.Where(i => i.IssuedDate < to);

        return await ReadInvoicesAsync(query, Math.Max(skip, 0), Math.Clamp(take, 1, MaxTake));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<InvoiceDto>> Get(int id)
    {
        var invoices = await ReadInvoicesAsync(
            db.Invoices.AsNoTracking().Where(i => i.Id == id),
            skip: 0,
            take: 1);
        return invoices.Count == 0 ? NotFound() : invoices[0];
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Dentist,Receptionist")]
    public async Task<ActionResult<InvoiceDto>> Create(CreateInvoiceRequest request)
    {
        if (request.LineItems.Count == 0)
            return BadRequest(new { message = "An invoice needs at least one line item" });
        if (!await db.Patients.AnyAsync(p => p.Id == request.PatientId))
            return BadRequest(new { message = "Unknown patient" });

        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        var invoice = new Invoice
        {
            PatientId = request.PatientId,
            CreatedByUserId = userId,
            IssuedDate = DateTime.Now,
            DueDate = request.DueDate,
            Notes = request.Notes,
            Status = InvoiceStatus.Unpaid
        };
        foreach (var item in request.LineItems)
        {
            invoice.LineItems.Add(new InvoiceLineItem
            {
                TreatmentTypeId = item.TreatmentTypeId,
                Description = item.Description,
                ToothNumber = item.ToothNumber,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity
            });
        }
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = invoice.Id }, await Get(invoice.Id));
    }

    [HttpPost("{id:int}/payments")]
    [Authorize(Roles = "Admin,Dentist,Receptionist")]
    public async Task<ActionResult<InvoiceDto>> RecordPayment(int id, CreatePaymentRequest request)
    {
        if (request.Amount <= 0)
            return BadRequest(new { message = "Payment amount must be greater than zero" });

        var invoice = await db.Invoices.Include(i => i.LineItems).Include(i => i.Payments)
            .SingleOrDefaultAsync(i => i.Id == id);
        if (invoice is null) return NotFound();
        if (invoice.Status == InvoiceStatus.Cancelled)
            return BadRequest(new { message = "Cannot record a payment against a cancelled invoice" });
        if (!await db.PaymentMethods.AnyAsync(m => m.Id == request.PaymentMethodId))
            return BadRequest(new { message = "Unknown payment method" });

        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        invoice.Payments.Add(new Payment
        {
            Date = request.Date ?? DateTime.Now,
            Amount = request.Amount,
            PaymentMethodId = request.PaymentMethodId,
            ReferenceNumber = request.ReferenceNumber,
            RecordedByUserId = userId
        });

        decimal total = invoice.LineItems.Sum(l => l.UnitPrice * l.Quantity);
        decimal paid = invoice.Payments.Sum(p => p.Amount);
        invoice.Status = paid <= 0 ? InvoiceStatus.Unpaid
            : paid >= total ? InvoiceStatus.Paid
            : InvoiceStatus.PartiallyPaid;

        await db.SaveChangesAsync();
        return await Get(id);
    }

    [HttpPut("{id:int}/cancel")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Cancel(int id)
    {
        var invoice = await db.Invoices.FindAsync(id);
        if (invoice is null) return NotFound();
        invoice.Status = InvoiceStatus.Cancelled;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private async Task<List<InvoiceDto>> ReadInvoicesAsync(IQueryable<Invoice> query, int skip, int take)
    {
        var invoices = await query
            .OrderByDescending(i => i.IssuedDate)
            .ThenByDescending(i => i.Id)
            .Skip(skip)
            .Take(take)
            .Select(i => new InvoiceHeader
            {
                Id = i.Id,
                PatientId = i.PatientId,
                PatientName = i.Patient.FirstName + " " + i.Patient.LastName,
                IssuedDate = i.IssuedDate,
                DueDate = i.DueDate,
                Status = i.Status,
                Notes = i.Notes
            })
            .ToListAsync();

        if (invoices.Count == 0)
            return [];

        var invoiceIds = invoices.Select(i => i.Id).ToList();

        var lineItems = await db.InvoiceLineItems.AsNoTracking()
            .Where(l => invoiceIds.Contains(l.InvoiceId))
            .OrderBy(l => l.Id)
            .Select(l => new InvoiceLineItemRow
            {
                InvoiceId = l.InvoiceId,
                Item = new InvoiceLineItemDto
                {
                    Id = l.Id,
                    TreatmentTypeId = l.TreatmentTypeId,
                    Description = l.Description,
                    ToothNumber = l.ToothNumber,
                    UnitPrice = l.UnitPrice,
                    Quantity = l.Quantity
                }
            })
            .ToListAsync();

        var payments = await db.Payments.AsNoTracking()
            .Where(p => invoiceIds.Contains(p.InvoiceId))
            .OrderBy(p => p.Date)
            .ThenBy(p => p.Id)
            .Select(p => new PaymentRow
            {
                InvoiceId = p.InvoiceId,
                Payment = new PaymentDto
                {
                    Id = p.Id,
                    Date = p.Date,
                    Amount = p.Amount,
                    PaymentMethodId = p.PaymentMethodId,
                    PaymentMethodName = p.PaymentMethod.Name,
                    ReferenceNumber = p.ReferenceNumber,
                    RecordedByName = p.RecordedBy.FullName
                }
            })
            .ToListAsync();

        var lineItemsByInvoice = lineItems
            .GroupBy(l => l.InvoiceId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Item).ToList());
        var paymentsByInvoice = payments
            .GroupBy(p => p.InvoiceId)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Payment).ToList());

        return invoices.Select(i => new InvoiceDto
        {
            Id = i.Id,
            PatientId = i.PatientId,
            PatientName = i.PatientName,
            IssuedDate = i.IssuedDate,
            DueDate = i.DueDate,
            Status = i.Status,
            Notes = i.Notes,
            LineItems = lineItemsByInvoice.GetValueOrDefault(i.Id) ?? [],
            Payments = paymentsByInvoice.GetValueOrDefault(i.Id) ?? []
        }).ToList();
    }

    private sealed record InvoiceHeader
    {
        public int Id { get; init; }
        public int PatientId { get; init; }
        public string PatientName { get; init; } = "";
        public DateTime IssuedDate { get; init; }
        public DateTime? DueDate { get; init; }
        public InvoiceStatus Status { get; init; }
        public string? Notes { get; init; }
    }

    private sealed record InvoiceLineItemRow
    {
        public int InvoiceId { get; init; }
        public InvoiceLineItemDto Item { get; init; } = new();
    }

    private sealed record PaymentRow
    {
        public int InvoiceId { get; init; }
        public PaymentDto Payment { get; init; } = new();
    }
}
