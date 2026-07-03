using DentalClinic.Api.Data;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

/// <summary>Read-only per-patient accounts-receivable view, derived from Invoices/Payments.</summary>
[ApiController]
[Authorize]
[Route("api/accounts")]
public class AccountsController(ClinicDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<PatientAccountDto>>> List()
    {
        var rows = await db.Patients.AsNoTracking()
            .Where(p => p.Invoices.Any())
            .Select(p => new PatientAccountDto
            {
                PatientId = p.Id,
                PatientName = p.FirstName + " " + p.LastName,
                InvoiceCount = p.Invoices.Count,
                TotalBilled = p.Invoices.SelectMany(i => i.LineItems).Sum(l => (decimal?)(l.UnitPrice * l.Quantity)) ?? 0,
                TotalPaid = p.Invoices.SelectMany(i => i.Payments).Sum(pm => (decimal?)pm.Amount) ?? 0,
                LastActivity = p.Invoices.Select(i => (DateTime?)i.IssuedDate)
                    .Concat(p.Invoices.SelectMany(i => i.Payments).Select(pm => (DateTime?)pm.Date))
                    .Max()
            })
            .ToListAsync();

        return rows
            .Select(r => r with { Balance = r.TotalBilled - r.TotalPaid })
            .OrderByDescending(r => r.Balance)
            .ToList();
    }

    [HttpGet("{patientId:int}/ledger")]
    public async Task<ActionResult<List<LedgerEntryDto>>> Ledger(int patientId)
    {
        if (!await db.Patients.AnyAsync(p => p.Id == patientId)) return NotFound();

        var invoiceEntries = await db.Invoices.AsNoTracking()
            .Where(i => i.PatientId == patientId)
            .Select(i => new
            {
                Date = i.IssuedDate,
                Type = "Invoice",
                Description = $"Invoice {i.Id}",
                Amount = i.LineItems.Sum(l => (decimal?)(l.UnitPrice * l.Quantity)) ?? 0
            })
            .ToListAsync();

        var paymentEntries = await db.Payments.AsNoTracking()
            .Where(p => p.Invoice.PatientId == patientId)
            .Select(p => new
            {
                Date = p.Date,
                Type = "Payment",
                Description = $"Payment via {p.PaymentMethod.Name}",
                Amount = p.Amount
            })
            .ToListAsync();

        var ordered = invoiceEntries
            .Select(e => (e.Date, e.Type, e.Description, Debit: e.Amount, Credit: 0m))
            .Concat(paymentEntries.Select(e => (e.Date, e.Type, e.Description, Debit: 0m, Credit: e.Amount)))
            .OrderBy(e => e.Date)
            .ToList();

        decimal running = 0;
        var result = new List<LedgerEntryDto>();
        foreach (var e in ordered)
        {
            running += e.Debit - e.Credit;
            result.Add(new LedgerEntryDto
            {
                Date = e.Date,
                Type = e.Type,
                Description = e.Description,
                Debit = e.Debit,
                Credit = e.Credit,
                RunningBalance = running
            });
        }
        return result;
    }
}
