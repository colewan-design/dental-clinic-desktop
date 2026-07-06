using DentalClinic.Api.Data;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

/// <summary>Revenue/treatment/patient analytics for the Reports page.</summary>
[ApiController]
[Authorize(Roles = "Admin,Dentist")]
[Route("api/reports")]
public class ReportsController(ClinicDbContext db) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<ReportsDto>> Summary()
    {
        var sixMonthsAgo = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);
        var windowEnd = sixMonthsAgo.AddMonths(6);

        // Revenue by month, last 6 months (from recorded payments).
        var payments = await db.Payments.AsNoTracking()
            .Where(p => p.Date >= sixMonthsAgo && p.Date < windowEnd)
            .GroupBy(p => new { p.Date.Year, p.Date.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Revenue = g.Sum(p => p.Amount) })
            .ToListAsync();
        var revenueByMonth = Enumerable.Range(0, 6)
            .Select(offset => sixMonthsAgo.AddMonths(offset))
            .Select(month => new MonthlyRevenueDto
            {
                Month = month.ToString("MMM yyyy"),
                Revenue = payments
                    .Where(p => p.Year == month.Year && p.Month == month.Month)
                    .Select(p => p.Revenue)
                    .SingleOrDefault()
            })
            .ToList();

        // Revenue by treatment category (billed line-item totals).
        var revenueByCategory = await db.InvoiceLineItems.AsNoTracking()
            .Where(l => l.TreatmentTypeId != null && l.Invoice.IssuedDate >= sixMonthsAgo && l.Invoice.IssuedDate < windowEnd)
            .GroupBy(l => l.TreatmentType!.Category)
            .Select(g => new CategoryRevenueDto { Category = g.Key, Revenue = g.Sum(l => l.UnitPrice * l.Quantity) })
            .ToListAsync();

        var topTreatments = await db.InvoiceLineItems.AsNoTracking()
            .Where(l => l.TreatmentTypeId != null && l.Invoice.IssuedDate >= sixMonthsAgo && l.Invoice.IssuedDate < windowEnd)
            .GroupBy(l => l.TreatmentType!.Name)
            .Select(g => new TreatmentCountDto { TreatmentName = g.Key, Count = g.Count() })
            .OrderByDescending(t => t.Count)
            .Take(5)
            .ToListAsync();

        // New patients by month, approximated by each patient's earliest appointment.
        var firstVisits = await db.Appointments.AsNoTracking()
            .GroupBy(a => a.PatientId)
            .Select(g => g.Min(a => a.Start))
            .Where(d => d >= sixMonthsAgo && d < windowEnd)
            .GroupBy(d => new { d.Year, d.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Count = g.Count() })
            .ToListAsync();
        var newPatientsByMonth = Enumerable.Range(0, 6)
            .Select(offset => sixMonthsAgo.AddMonths(offset))
            .Select(month => new MonthlyCountDto
            {
                Month = month.ToString("MMM yyyy"),
                Count = firstVisits
                    .Where(d => d.Year == month.Year && d.Month == month.Month)
                    .Select(d => d.Count)
                    .SingleOrDefault()
            })
            .ToList();

        // Completion rate: of appointments that have concluded (not still scheduled), how many were completed.
        int completed = await db.Appointments.CountAsync(a => a.Status == AppointmentStatus.Completed);
        int concluded = await db.Appointments.CountAsync(a =>
            a.Status == AppointmentStatus.Completed || a.Status == AppointmentStatus.Cancelled || a.Status == AppointmentStatus.NoShow);
        double completionRate = concluded == 0 ? 0 : (double)completed / concluded;

        return new ReportsDto
        {
            RevenueByMonth = revenueByMonth,
            RevenueByCategory = revenueByCategory,
            TopTreatments = topTreatments,
            NewPatientsByMonth = newPatientsByMonth,
            AppointmentCompletionRate = completionRate
        };
    }
}
