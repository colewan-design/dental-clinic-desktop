using DentalClinic.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace DentalClinic.Api.Data;

public class ClinicDbContext(DbContextOptions<ClinicDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<ToothRecord> ToothRecords => Set<ToothRecord>();
    public DbSet<ToothHistoryEntry> ToothHistoryEntries => Set<ToothHistoryEntry>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    public DbSet<TreatmentType> TreatmentTypes => Set<TreatmentType>();
    public DbSet<PaymentMethod> PaymentMethods => Set<PaymentMethod>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<InvoiceLineItem> InvoiceLineItems => Set<InvoiceLineItem>();
    public DbSet<Payment> Payments => Set<Payment>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<StockItem> StockItems => Set<StockItem>();
    public DbSet<StockAdjustment> StockAdjustments => Set<StockAdjustment>();
    public DbSet<Peripheral> Peripherals => Set<Peripheral>();
    public DbSet<SupportTicket> SupportTickets => Set<SupportTicket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Username)
            .IsUnique();

        // One current-state record per tooth per patient
        modelBuilder.Entity<ToothRecord>()
            .HasIndex(t => new { t.PatientId, t.ToothNumber })
            .IsUnique();

        modelBuilder.Entity<ToothHistoryEntry>()
            .HasOne(h => h.Dentist)
            .WithMany()
            .HasForeignKey(h => h.DentistId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Appointment>()
            .HasOne(a => a.Dentist)
            .WithMany()
            .HasForeignKey(a => a.DentistId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TreatmentType>()
            .HasIndex(t => t.Name)
            .IsUnique();

        modelBuilder.Entity<PaymentMethod>()
            .HasIndex(p => p.Name)
            .IsUnique();

        modelBuilder.Entity<Invoice>()
            .HasOne(i => i.CreatedBy)
            .WithMany()
            .HasForeignKey(i => i.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<InvoiceLineItem>()
            .HasOne(l => l.TreatmentType)
            .WithMany(t => t.LineItems)
            .HasForeignKey(l => l.TreatmentTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Payment>()
            .HasOne(p => p.PaymentMethod)
            .WithMany(m => m.Payments)
            .HasForeignKey(p => p.PaymentMethodId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Payment>()
            .HasOne(p => p.RecordedBy)
            .WithMany()
            .HasForeignKey(p => p.RecordedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Purchase>()
            .HasOne(p => p.RecordedBy)
            .WithMany()
            .HasForeignKey(p => p.RecordedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<StockAdjustment>()
            .HasOne(a => a.AdjustedBy)
            .WithMany()
            .HasForeignKey(a => a.AdjustedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SupportTicket>()
            .HasOne(t => t.RaisedBy)
            .WithMany()
            .HasForeignKey(t => t.RaisedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SupportTicket>()
            .HasOne(t => t.AssignedTo)
            .WithMany()
            .HasForeignKey(t => t.AssignedToUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<SupportTicket>()
            .HasOne(t => t.Patient)
            .WithMany()
            .HasForeignKey(t => t.PatientId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
