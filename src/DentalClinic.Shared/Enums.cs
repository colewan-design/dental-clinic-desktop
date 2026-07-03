namespace DentalClinic.Shared;

public enum UserRole
{
    Admin = 0,
    Dentist = 1,
    Hygienist = 2,
    Receptionist = 3
}

public enum ToothCondition
{
    Healthy = 0,
    Decayed = 1,
    Filled = 2,
    Crowned = 3,
    RootCanal = 4,
    Missing = 5,
    NeedsExtraction = 6,
    Implant = 7,
    Bridge = 8
}

public enum ProcedureType
{
    Checkup = 0,
    Cleaning = 1,
    Filling = 2,
    Extraction = 3,
    RootCanal = 4,
    Crown = 5,
    Bridge = 6,
    Implant = 7,
    Whitening = 8,
    XRay = 9,
    Other = 10
}

public enum ToothSurface
{
    None = 0,
    Mesial = 1,
    Distal = 2,
    Occlusal = 3,
    Buccal = 4,
    Lingual = 5,
    Incisal = 6
}

public enum AppointmentStatus
{
    Scheduled = 0,
    Completed = 1,
    Cancelled = 2,
    NoShow = 3
}

public enum TreatmentCategory
{
    Medical = 0,
    Cosmetic = 1
}

public enum InvoiceStatus
{
    Unpaid = 0,
    PartiallyPaid = 1,
    Paid = 2,
    Cancelled = 3
}

public enum PeripheralStatus
{
    Active = 0,
    UnderMaintenance = 1,
    Retired = 2
}

public enum SupportTicketStatus
{
    Open = 0,
    InProgress = 1,
    Resolved = 2,
    Closed = 3
}

public enum SupportTicketPriority
{
    Low = 0,
    Medium = 1,
    High = 2,
    Urgent = 3
}

public enum PurchaseCategory
{
    Supplies = 0,
    Equipment = 1,
    Utilities = 2,
    Maintenance = 3,
    Other = 4
}
