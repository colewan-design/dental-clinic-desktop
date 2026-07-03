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

        // Revenue by month, last 6 months (from recorded payments).
        var payments = await db.Payments.AsNoTracking()
            .Where(p => p.Date >= sixMonthsAgo)
            .Select(p => new { p.Date, p.Amount })
            .ToListAsync();
        var revenueByMonth = Enumerable.Range(0, 6)
            .Select(offset => sixMonthsAgo.AddMonths(offset))
            .Select(month => new MonthlyRevenueDto
            {
                Month = month.ToString("MMM yyyy"),
                Revenue = payments.Where(p => p.Date.Year == month.Year && p.Date.Month == month.Month).Sum(p => p.Amount)
            })
            .ToList();

        // Revenue by treatment category (billed line-item totals).
        var lineItems = await db.InvoiceLineItems.AsNoTracking()
            .Where(l => l.TreatmentTypeId != null)
            .Select(l => new { l.TreatmentType!.Category, l.TreatmentType.Name, LineTotal = l.UnitPrice * l.Quantity })
            .ToListAsync();
        var revenueByCategory = lineItems
            .GroupBy(l => l.Category)
            .Select(g => new CategoryRevenueDto { Category = g.Key, Revenue = g.Sum(x => x.LineTotal) })
            .ToList();

        var topTreatments = lineItems
            .GroupBy(l => l.Name)
            .Select(g => new TreatmentCountDto { TreatmentName = g.Key, Count = g.Count() })
            .OrderByDescending(t => t.Count)
            .Take(5)
            .ToList();

        // New patients by month, approximated by each patient's earliest appointment.
        var firstVisits = await db.Appointments.AsNoTracking()
            .GroupBy(a => a.PatientId)
            .Select(g => g.Min(a => a.Start))
            .ToListAsync();
        var newPatientsByMonth = Enumerable.Range(0, 6)
            .Select(offset => sixMonthsAgo.AddMonths(offset))
            .Select(month => new MonthlyCountDto
            {
                Month = month.ToString("MMM yyyy"),
                Count = firstVisits.Count(d => d.Year == month.Year && d.Month == month.Month)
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
