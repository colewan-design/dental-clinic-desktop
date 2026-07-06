using DentalClinic.Api.Data;
using DentalClinic.Shared;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Controllers;

/// <summary>Aggregate KPI summary shown on the home dashboard.</summary>
[ApiController]
[Authorize]
[Route("api/dashboard")]
public class DashboardController(ClinicDbContext db) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> Summary()
    {
        var today = DateTime.Today;
        var monthStart = new DateTime(today.Year, today.Month, 1);
        var weekStart = today.AddDays(-6);

        int totalPatients = await db.Patients.CountAsync();

        int todayAppointments = await db.Appointments
            .CountAsync(a => a.Start >= today && a.Start < today.AddDays(1));

        int upcomingAppointments = await db.Appointments
            .CountAsync(a => a.Status == AppointmentStatus.Scheduled && a.Start >= today && a.Start < today.AddDays(8));

        decimal revenueThisMonth = await db.Payments
            .Where(p => p.Date >= monthStart)
            .SumAsync(p => (decimal?)p.Amount) ?? 0;

        decimal billedBalance = await db.InvoiceLineItems
            .Where(l => l.Invoice.Status != InvoiceStatus.Cancelled)
            .SumAsync(l => (decimal?)(l.UnitPrice * l.Quantity)) ?? 0;
        decimal paidBalance = await db.Payments
            .Where(p => p.Invoice.Status != InvoiceStatus.Cancelled)
            .SumAsync(p => (decimal?)p.Amount) ?? 0;
        decimal outstandingBalance = billedBalance - paidBalance;

        int lowStockCount = await db.StockItems.CountAsync(s => s.QuantityOnHand <= s.ReorderThreshold);

        int openTickets = await db.SupportTickets
            .CountAsync(t => t.Status == SupportTicketStatus.Open || t.Status == SupportTicketStatus.InProgress);

        var recentPayments = await db.Payments
            .Where(p => p.Date >= weekStart)
            .Select(p => new { p.Date, p.Amount })
            .ToListAsync();
        var revenueLast7Days = Enumerable.Range(0, 7)
            .Select(offset => weekStart.AddDays(offset))
            .Select(day => new DailyRevenuePointDto
            {
                Date = day,
                Revenue = recentPayments.Where(p => p.Date.Date == day.Date).Sum(p => p.Amount)
            })
            .ToList();

        var appointmentStatusBreakdown = await db.Appointments
            .GroupBy(a => a.Status)
            .Select(g => new AppointmentStatusCountDto { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        return new DashboardSummaryDto
        {
            TotalPatients = totalPatients,
            TodayAppointments = todayAppointments,
            UpcomingAppointments = upcomingAppointments,
            RevenueThisMonth = revenueThisMonth,
            OutstandingBalance = outstandingBalance,
            LowStockCount = lowStockCount,
            OpenTickets = openTickets,
            RevenueLast7Days = revenueLast7Days,
            AppointmentStatusBreakdown = appointmentStatusBreakdown
        };
    }
}
