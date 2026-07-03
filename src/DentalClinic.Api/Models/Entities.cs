using DentalClinic.Shared;

namespace DentalClinic.Api.Models;

public class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public UserRole Role { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Patient
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public DateTime DateOfBirth { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
    public string? Allergies { get; set; }
    public string? MedicalNotes { get; set; }
    public string? InsuranceProvider { get; set; }
    public string? InsuranceNumber { get; set; }

    public List<ToothRecord> ToothRecords { get; set; } = [];
    public List<Appointment> Appointments { get; set; } = [];
    public List<Invoice> Invoices { get; set; } = [];
}

/// <summary>Current state of one tooth for one patient. Created lazily on first treatment;
/// teeth without a record are implicitly healthy.</summary>
public class ToothRecord
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    public int ToothNumber { get; set; }            // FDI notation
    public ToothCondition Condition { get; set; }

    public List<ToothHistoryEntry> History { get; set; } = [];
}

public class ToothHistoryEntry
{
    public int Id { get; set; }
    public int ToothRecordId { get; set; }
    public ToothRecord ToothRecord { get; set; } = null!;
    public DateTime Date { get; set; }
    public int DentistId { get; set; }
    public User Dentist { get; set; } = null!;
    public ProcedureType Procedure { get; set; }
    public ToothSurface Surface { get; set; }
    public string? Notes { get; set; }
    public ToothCondition ConditionAfter { get; set; }
}

public class Appointment
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    public int DentistId { get; set; }
    public User Dentist { get; set; } = null!;
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public string? Reason { get; set; }
    public AppointmentStatus Status { get; set; }
}

// ---------- Treatments catalog ----------

public class TreatmentType
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public TreatmentCategory Category { get; set; }
    public ProcedureType? LinkedProcedure { get; set; }
    public decimal DefaultPrice { get; set; }
    public bool IsActive { get; set; } = true;

    public List<InvoiceLineItem> LineItems { get; set; } = [];
}

// ---------- Billing: payment methods, invoices, payments ----------

public class PaymentMethod
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public bool IsActive { get; set; } = true;

    public List<Payment> Payments { get; set; } = [];
}

public class Invoice
{
    public int Id { get; set; }
    public int PatientId { get; set; }
    public Patient Patient { get; set; } = null!;
    public DateTime IssuedDate { get; set; }
    public DateTime? DueDate { get; set; }
    public InvoiceStatus Status { get; set; }
    public string? Notes { get; set; }
    public int CreatedByUserId { get; set; }
    public User CreatedBy { get; set; } = null!;

    public List<InvoiceLineItem> LineItems { get; set; } = [];
    public List<Payment> Payments { get; set; } = [];
}

public class InvoiceLineItem
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public int? TreatmentTypeId { get; set; }
    public TreatmentType? TreatmentType { get; set; }
    public string Description { get; set; } = "";
    public int? ToothNumber { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; } = 1;
}

public class Payment
{
    public int Id { get; set; }
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public int PaymentMethodId { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = null!;
    public string? ReferenceNumber { get; set; }
    public int RecordedByUserId { get; set; }
    public User RecordedBy { get; set; } = null!;
}

// ---------- Purchases (clinic expenses) ----------

public class Purchase
{
    public int Id { get; set; }
    public string VendorName { get; set; } = "";
    public PurchaseCategory Category { get; set; }
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public DateTime PurchaseDate { get; set; }
    public string? ReferenceNumber { get; set; }
    public int RecordedByUserId { get; set; }
    public User RecordedBy { get; set; } = null!;
}

// ---------- Stock / inventory ----------

public class StockItem
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Sku { get; set; }
    public string Unit { get; set; } = "";
    public int QuantityOnHand { get; set; }
    public int ReorderThreshold { get; set; }
    public decimal UnitCost { get; set; }
    public string? Supplier { get; set; }

    public List<StockAdjustment> Adjustments { get; set; } = [];
}

public class StockAdjustment
{
    public int Id { get; set; }
    public int StockItemId { get; set; }
    public StockItem StockItem { get; set; } = null!;
    public DateTime Date { get; set; }
    public int QuantityChange { get; set; }
    public string? Reason { get; set; }
    public int AdjustedByUserId { get; set; }
    public User AdjustedBy { get; set; } = null!;
}

// ---------- Peripherals / equipment ----------

public class Peripheral
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? SerialNumber { get; set; }
    public string? Location { get; set; }
    public PeripheralStatus Status { get; set; }
    public DateTime? PurchaseDate { get; set; }
    public DateTime? LastMaintenanceDate { get; set; }
    public string? Notes { get; set; }
}

// ---------- Support tickets ----------

public class SupportTicket
{
    public int Id { get; set; }
    public string Subject { get; set; } = "";
    public string Description { get; set; } = "";
    public SupportTicketStatus Status { get; set; }
    public SupportTicketPriority Priority { get; set; }
    public int? PatientId { get; set; }
    public Patient? Patient { get; set; }
    public int RaisedByUserId { get; set; }
    public User RaisedBy { get; set; } = null!;
    public int? AssignedToUserId { get; set; }
    public User? AssignedTo { get; set; }
    public DateTime CreatedDate { get; set; }
    public DateTime? ResolvedDate { get; set; }
}
