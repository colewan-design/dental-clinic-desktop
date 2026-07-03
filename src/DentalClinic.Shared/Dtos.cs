namespace DentalClinic.Shared;

// ---------- Auth ----------

public record LoginRequest(string Username, string Password);

public record LoginResponse(string Token, int UserId, string FullName, UserRole Role);

// ---------- Patients ----------

public record PatientDto
{
    public int Id { get; init; }
    public string FirstName { get; init; } = "";
    public string LastName { get; init; } = "";
    public DateTime DateOfBirth { get; init; }
    public string? Phone { get; init; }
    public string? Email { get; init; }
    public string? Address { get; init; }
    public string? Allergies { get; init; }
    public string? MedicalNotes { get; init; }
    public string? InsuranceProvider { get; init; }
    public string? InsuranceNumber { get; init; }

    public string FullName => $"{FirstName} {LastName}";
    public int Age => (int)((DateTime.Today - DateOfBirth.Date).TotalDays / 365.2425);
}

// ---------- Odontogram / tooth history ----------

/// <summary>Current state of one tooth for a patient (FDI number).</summary>
public record ToothRecordDto
{
    public int ToothNumber { get; init; }           // FDI notation, e.g. 11..18, 21..28, 31..38, 41..48
    public ToothCondition Condition { get; init; }
    public int HistoryCount { get; init; }
    public DateTime? LastTreated { get; init; }
}

public record ToothHistoryEntryDto
{
    public int Id { get; init; }
    public int ToothNumber { get; init; }
    public DateTime Date { get; init; }
    public string DentistName { get; init; } = "";
    public ProcedureType Procedure { get; init; }
    public ToothSurface Surface { get; init; }
    public string? Notes { get; init; }
    public ToothCondition ConditionAfter { get; init; }
}

public record CreateToothHistoryRequest
{
    public DateTime? Date { get; init; }             // defaults to now on the server
    public ProcedureType Procedure { get; init; }
    public ToothSurface Surface { get; init; }
    public string? Notes { get; init; }
    public ToothCondition ConditionAfter { get; init; }
}

// ---------- Appointments ----------

public record AppointmentDto
{
    public int Id { get; init; }
    public int PatientId { get; init; }
    public string PatientName { get; init; } = "";
    public int DentistId { get; init; }
    public string DentistName { get; init; } = "";
    public DateTime Start { get; init; }
    public DateTime End { get; init; }
    public string? Reason { get; init; }
    public AppointmentStatus Status { get; init; }
}

public record CreateAppointmentRequest
{
    public int PatientId { get; init; }
    public int DentistId { get; init; }
    public DateTime Start { get; init; }
    public DateTime End { get; init; }
    public string? Reason { get; init; }
}

// ---------- Users ----------

public record UserDto
{
    public int Id { get; init; }
    public string Username { get; init; } = "";
    public string FullName { get; init; } = "";
    public UserRole Role { get; init; }
}

// ---------- Staff ----------

public record StaffDto
{
    public int Id { get; init; }
    public string Username { get; init; } = "";
    public string FullName { get; init; } = "";
    public UserRole Role { get; init; }
    public bool IsActive { get; init; }
}

public record CreateStaffRequest
{
    public string Username { get; init; } = "";
    public string Password { get; init; } = "";
    public string FullName { get; init; } = "";
    public UserRole Role { get; init; }
}

public record UpdateStaffRequest
{
    public string FullName { get; init; } = "";
    public UserRole Role { get; init; }
    public string? NewPassword { get; init; }
}

// ---------- Treatments ----------

public record TreatmentTypeDto
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string? Description { get; init; }
    public TreatmentCategory Category { get; init; }
    public ProcedureType? LinkedProcedure { get; init; }
    public decimal DefaultPrice { get; init; }
    public bool IsActive { get; init; }
}

// ---------- Payment methods ----------

public record PaymentMethodDto
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public bool IsActive { get; init; }
}

// ---------- Invoices / Sales ----------

public record InvoiceLineItemDto
{
    public int Id { get; init; }
    public int? TreatmentTypeId { get; init; }
    public string Description { get; init; } = "";
    public int? ToothNumber { get; init; }
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; }
    public decimal LineTotal => UnitPrice * Quantity;
}

public record PaymentDto
{
    public int Id { get; init; }
    public DateTime Date { get; init; }
    public decimal Amount { get; init; }
    public int PaymentMethodId { get; init; }
    public string PaymentMethodName { get; init; } = "";
    public string? ReferenceNumber { get; init; }
    public string RecordedByName { get; init; } = "";
}

public record InvoiceDto
{
    public int Id { get; init; }
    public int PatientId { get; init; }
    public string PatientName { get; init; } = "";
    public DateTime IssuedDate { get; init; }
    public DateTime? DueDate { get; init; }
    public InvoiceStatus Status { get; init; }
    public string? Notes { get; init; }
    public List<InvoiceLineItemDto> LineItems { get; init; } = [];
    public List<PaymentDto> Payments { get; init; } = [];

    public string InvoiceNumber => $"INV-{Id:D6}";
    public decimal Total => LineItems.Sum(l => l.LineTotal);
    public decimal AmountPaid => Payments.Sum(p => p.Amount);
    public decimal Balance => Total - AmountPaid;
}

public record CreateInvoiceLineItemRequest
{
    public int? TreatmentTypeId { get; init; }
    public string Description { get; init; } = "";
    public int? ToothNumber { get; init; }
    public decimal UnitPrice { get; init; }
    public int Quantity { get; init; } = 1;
}

public record CreateInvoiceRequest
{
    public int PatientId { get; init; }
    public DateTime? DueDate { get; init; }
    public string? Notes { get; init; }
    public List<CreateInvoiceLineItemRequest> LineItems { get; init; } = [];
}

public record CreatePaymentRequest
{
    public decimal Amount { get; init; }
    public int PaymentMethodId { get; init; }
    public string? ReferenceNumber { get; init; }
    public DateTime? Date { get; init; }
}

// ---------- Accounts (read-only ledger) ----------

public record PatientAccountDto
{
    public int PatientId { get; init; }
    public string PatientName { get; init; } = "";
    public int InvoiceCount { get; init; }
    public decimal TotalBilled { get; init; }
    public decimal TotalPaid { get; init; }
    public decimal Balance { get; init; }
    public DateTime? LastActivity { get; init; }
}

public record LedgerEntryDto
{
    public DateTime Date { get; init; }
    public string Type { get; init; } = "";
    public string Description { get; init; } = "";
    public decimal Debit { get; init; }
    public decimal Credit { get; init; }
    public decimal RunningBalance { get; init; }
}

// ---------- Purchases ----------

public record PurchaseDto
{
    public int Id { get; init; }
    public string VendorName { get; init; } = "";
    public PurchaseCategory Category { get; init; }
    public string Description { get; init; } = "";
    public decimal Amount { get; init; }
    public DateTime PurchaseDate { get; init; }
    public string? ReferenceNumber { get; init; }
    public string RecordedByName { get; init; } = "";
}

public record CreatePurchaseRequest
{
    public string VendorName { get; init; } = "";
    public PurchaseCategory Category { get; init; }
    public string Description { get; init; } = "";
    public decimal Amount { get; init; }
    public DateTime? PurchaseDate { get; init; }
    public string? ReferenceNumber { get; init; }
}

// ---------- Stock ----------

public record StockItemDto
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string? Sku { get; init; }
    public string Unit { get; init; } = "";
    public int QuantityOnHand { get; init; }
    public int ReorderThreshold { get; init; }
    public decimal UnitCost { get; init; }
    public string? Supplier { get; init; }
    public bool IsLowStock => QuantityOnHand <= ReorderThreshold;
}

public record CreateStockItemRequest
{
    public string Name { get; init; } = "";
    public string? Sku { get; init; }
    public string Unit { get; init; } = "";
    public int ReorderThreshold { get; init; }
    public decimal UnitCost { get; init; }
    public string? Supplier { get; init; }
    public int InitialQuantity { get; init; }
}

public record UpdateStockItemRequest
{
    public string Name { get; init; } = "";
    public string? Sku { get; init; }
    public string Unit { get; init; } = "";
    public int ReorderThreshold { get; init; }
    public decimal UnitCost { get; init; }
    public string? Supplier { get; init; }
}

public record AdjustStockRequest
{
    public int QuantityChange { get; init; }
    public string? Reason { get; init; }
}

public record StockAdjustmentDto
{
    public int Id { get; init; }
    public DateTime Date { get; init; }
    public int QuantityChange { get; init; }
    public string? Reason { get; init; }
    public string AdjustedByName { get; init; } = "";
}

// ---------- Peripherals ----------

public record PeripheralDto
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public string? SerialNumber { get; init; }
    public string? Location { get; init; }
    public PeripheralStatus Status { get; init; }
    public DateTime? PurchaseDate { get; init; }
    public DateTime? LastMaintenanceDate { get; init; }
    public string? Notes { get; init; }
}

// ---------- Support tickets ----------

public record SupportTicketDto
{
    public int Id { get; init; }
    public string Subject { get; init; } = "";
    public string Description { get; init; } = "";
    public SupportTicketStatus Status { get; init; }
    public SupportTicketPriority Priority { get; init; }
    public int? PatientId { get; init; }
    public string? PatientName { get; init; }
    public string RaisedByName { get; init; } = "";
    public int? AssignedToUserId { get; init; }
    public string? AssignedToName { get; init; }
    public DateTime CreatedDate { get; init; }
    public DateTime? ResolvedDate { get; init; }
}

public record CreateSupportTicketRequest
{
    public string Subject { get; init; } = "";
    public string Description { get; init; } = "";
    public SupportTicketPriority Priority { get; init; }
    public int? PatientId { get; init; }
}

public record UpdateSupportTicketStatusRequest
{
    public SupportTicketStatus Status { get; init; }
    public int? AssignedToUserId { get; init; }
}

// ---------- Dashboard ----------

public record DailyRevenuePointDto
{
    public DateTime Date { get; init; }
    public decimal Revenue { get; init; }
}

public record AppointmentStatusCountDto
{
    public AppointmentStatus Status { get; init; }
    public int Count { get; init; }
}

public record DashboardSummaryDto
{
    public int TotalPatients { get; init; }
    public int TodayAppointments { get; init; }
    public int UpcomingAppointments { get; init; }
    public decimal RevenueThisMonth { get; init; }
    public decimal OutstandingBalance { get; init; }
    public int LowStockCount { get; init; }
    public int OpenTickets { get; init; }
    public List<DailyRevenuePointDto> RevenueLast7Days { get; init; } = [];
    public List<AppointmentStatusCountDto> AppointmentStatusBreakdown { get; init; } = [];
}

// ---------- Reports ----------

public record MonthlyRevenueDto
{
    public string Month { get; init; } = "";
    public decimal Revenue { get; init; }
}

public record CategoryRevenueDto
{
    public TreatmentCategory Category { get; init; }
    public decimal Revenue { get; init; }
}

public record TreatmentCountDto
{
    public string TreatmentName { get; init; } = "";
    public int Count { get; init; }
}

public record MonthlyCountDto
{
    public string Month { get; init; } = "";
    public int Count { get; init; }
}

public record ReportsDto
{
    public List<MonthlyRevenueDto> RevenueByMonth { get; init; } = [];
    public List<CategoryRevenueDto> RevenueByCategory { get; init; } = [];
    public List<TreatmentCountDto> TopTreatments { get; init; } = [];
    public List<MonthlyCountDto> NewPatientsByMonth { get; init; } = [];
    public double AppointmentCompletionRate { get; init; }
}
