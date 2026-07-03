using DentalClinic.Api.Models;
using DentalClinic.Api.Services;
using DentalClinic.Shared;

namespace DentalClinic.Api.Data;

/// <summary>Seeds demo users, patients, tooth history and appointments on first run.</summary>
public static class DbSeeder
{
    public static void Seed(ClinicDbContext db)
    {
        if (db.Users.Any()) return;

        var admin = new User { Username = "admin", PasswordHash = PasswordHasher.Hash("admin123"), FullName = "System Admin", Role = UserRole.Admin, IsActive = true };
        var drCruz = new User { Username = "dcruz", PasswordHash = PasswordHasher.Hash("dentist123"), FullName = "Dr. Maria Cruz", Role = UserRole.Dentist, IsActive = true };
        var drReyes = new User { Username = "jreyes", PasswordHash = PasswordHasher.Hash("dentist123"), FullName = "Dr. Jose Reyes", Role = UserRole.Dentist, IsActive = true };
        var frontDesk = new User { Username = "reception", PasswordHash = PasswordHasher.Hash("reception123"), FullName = "Ana Santos", Role = UserRole.Receptionist, IsActive = true };
        db.Users.AddRange(admin, drCruz, drReyes, frontDesk);

        var patients = new List<Patient>
        {
            new() { FirstName = "Juan", LastName = "Dela Cruz", DateOfBirth = new DateTime(1988, 3, 14), Phone = "0917-555-0101", Email = "juan.delacruz@example.com", Address = "12 Mabini St, Batangas City", Allergies = "Penicillin", InsuranceProvider = "PhilHealth", InsuranceNumber = "PH-123456" },
            new() { FirstName = "Liza", LastName = "Manalo", DateOfBirth = new DateTime(1995, 7, 2), Phone = "0917-555-0102", Email = "liza.manalo@example.com", Address = "45 Rizal Ave, Lipa City", MedicalNotes = "Hypertension, on medication" },
            new() { FirstName = "Carlos", LastName = "Garcia", DateOfBirth = new DateTime(1979, 11, 23), Phone = "0917-555-0103", Address = "8 P. Burgos St, Tanauan", Allergies = "None known", InsuranceProvider = "Maxicare", InsuranceNumber = "MX-88421" },
            new() { FirstName = "Sofia", LastName = "Ramos", DateOfBirth = new DateTime(2003, 1, 30), Phone = "0917-555-0104", Email = "sofia.ramos@example.com", Address = "101 National Hwy, Sto. Tomas" },
            new() { FirstName = "Miguel", LastName = "Torres", DateOfBirth = new DateTime(1965, 9, 8), Phone = "0917-555-0105", Address = "3 Aguinaldo St, Batangas City", MedicalNotes = "Diabetic", Allergies = "Latex" },
        };
        db.Patients.AddRange(patients);
        db.SaveChanges();

        // Tooth history for Juan: a molar with a long treatment story, plus a couple of others.
        var juan = patients[0];
        AddTooth(db, juan, 16, ToothCondition.RootCanal, [
            (new DateTime(2024, 2, 10), drCruz, ProcedureType.Checkup, ToothSurface.None, "Deep caries found on first molar, sensitive to cold.", ToothCondition.Decayed),
            (new DateTime(2024, 2, 24), drCruz, ProcedureType.Filling, ToothSurface.Occlusal, "Composite filling placed on occlusal surface.", ToothCondition.Filled),
            (new DateTime(2025, 6, 5), drReyes, ProcedureType.RootCanal, ToothSurface.None, "Pulpitis under old filling; root canal performed over two sessions.", ToothCondition.RootCanal),
        ]);
        AddTooth(db, juan, 21, ToothCondition.Filled, [
            (new DateTime(2023, 8, 15), drCruz, ProcedureType.Filling, ToothSurface.Mesial, "Small mesial cavity, composite filling.", ToothCondition.Filled),
        ]);
        AddTooth(db, juan, 38, ToothCondition.Missing, [
            (new DateTime(2022, 5, 20), drReyes, ProcedureType.Extraction, ToothSurface.None, "Impacted wisdom tooth extracted under local anesthesia.", ToothCondition.Missing),
        ]);

        // Liza: crown on a premolar
        var liza = patients[1];
        AddTooth(db, liza, 24, ToothCondition.Crowned, [
            (new DateTime(2024, 10, 1), drCruz, ProcedureType.RootCanal, ToothSurface.None, "Fractured premolar, root canal done.", ToothCondition.RootCanal),
            (new DateTime(2024, 10, 22), drCruz, ProcedureType.Crown, ToothSurface.None, "Porcelain crown cemented.", ToothCondition.Crowned),
        ]);

        // Carlos: active decay to treat
        var carlos = patients[2];
        AddTooth(db, carlos, 46, ToothCondition.Decayed, [
            (new DateTime(2026, 6, 12), drReyes, ProcedureType.Checkup, ToothSurface.Occlusal, "Caries on occlusal surface, filling scheduled.", ToothCondition.Decayed),
        ]);
        AddTooth(db, carlos, 11, ToothCondition.Filled, [
            (new DateTime(2021, 3, 3), drCruz, ProcedureType.Filling, ToothSurface.Incisal, "Chipped incisor restored with composite.", ToothCondition.Filled),
        ]);

        // Appointments around today
        var today = DateTime.Today;
        db.Appointments.AddRange(
            new Appointment { Patient = juan, Dentist = drCruz, Start = today.AddHours(9), End = today.AddHours(10), Reason = "Post root canal check", Status = AppointmentStatus.Scheduled },
            new Appointment { Patient = carlos, Dentist = drReyes, Start = today.AddHours(10), End = today.AddHours(11), Reason = "Filling for tooth 46", Status = AppointmentStatus.Scheduled },
            new Appointment { Patient = liza, Dentist = drCruz, Start = today.AddDays(1).AddHours(14), End = today.AddDays(1).AddHours(15), Reason = "Cleaning", Status = AppointmentStatus.Scheduled },
            new Appointment { Patient = patients[3], Dentist = drReyes, Start = today.AddDays(-7).AddHours(11), End = today.AddDays(-7).AddHours(12), Reason = "First visit / checkup", Status = AppointmentStatus.Completed }
        );
        db.SaveChanges();

        // ---------- Payment methods ----------
        var cash = new PaymentMethod { Name = "Cash", IsActive = true };
        var card = new PaymentMethod { Name = "Card", IsActive = true };
        var gcash = new PaymentMethod { Name = "GCash", IsActive = true };
        var insurance = new PaymentMethod { Name = "Insurance", IsActive = true };
        var bankTransfer = new PaymentMethod { Name = "Bank Transfer", IsActive = true };
        db.PaymentMethods.AddRange(cash, card, gcash, insurance, bankTransfer);

        // ---------- Treatment catalog ----------
        var checkup = new TreatmentType { Name = "Consultation / Checkup", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.Checkup, DefaultPrice = 500m, Description = "General oral exam and consultation." };
        var cleaning = new TreatmentType { Name = "Dental Cleaning", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.Cleaning, DefaultPrice = 800m, Description = "Scaling and polishing." };
        var filling = new TreatmentType { Name = "Composite Filling", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.Filling, DefaultPrice = 1500m, Description = "Tooth-colored composite restoration." };
        var extraction = new TreatmentType { Name = "Tooth Extraction", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.Extraction, DefaultPrice = 2000m, Description = "Simple extraction under local anesthesia." };
        var rootCanal = new TreatmentType { Name = "Root Canal Treatment", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.RootCanal, DefaultPrice = 8000m, Description = "Endodontic therapy, per tooth." };
        var crown = new TreatmentType { Name = "Porcelain Crown", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.Crown, DefaultPrice = 12000m, Description = "Full-coverage porcelain crown." };
        var whitening = new TreatmentType { Name = "Teeth Whitening", Category = TreatmentCategory.Cosmetic, LinkedProcedure = ProcedureType.Whitening, DefaultPrice = 5000m, Description = "In-office professional whitening." };
        var implant = new TreatmentType { Name = "Dental Implant", Category = TreatmentCategory.Cosmetic, LinkedProcedure = ProcedureType.Implant, DefaultPrice = 45000m, Description = "Single-tooth titanium implant with crown." };
        var xray = new TreatmentType { Name = "Digital X-Ray", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.XRay, DefaultPrice = 350m, Description = "Digital periapical or bitewing X-ray." };
        db.TreatmentTypes.AddRange(checkup, cleaning, filling, extraction, rootCanal, crown, whitening, implant, xray);
        db.SaveChanges();

        // ---------- Invoices / payments ----------
        var sofia = patients[3];

        AddInvoice(db, juan, drCruz, new DateTime(2025, 6, 5), null,
            [(rootCanal, "Root canal treatment, tooth 16", 16, rootCanal.DefaultPrice, 1),
             (xray, "Pre-treatment X-ray", 16, xray.DefaultPrice, 1)],
            [(new DateTime(2025, 6, 5), insurance, admin, "Paid in full via PhilHealth")]);

        AddInvoice(db, liza, drCruz, new DateTime(2024, 10, 22), null,
            [(rootCanal, "Root canal treatment, tooth 24", 24, rootCanal.DefaultPrice, 1),
             (crown, "Porcelain crown, tooth 24", 24, crown.DefaultPrice, 1)],
            [(new DateTime(2024, 10, 22), card, admin, "Paid in full via card")]);

        AddInvoice(db, carlos, drReyes, today, today.AddDays(14),
            [(filling, "Composite filling, tooth 46", 46, filling.DefaultPrice, 1)],
            [(today, cash, frontDesk, "Partial payment on visit day")], partialPaymentAmount: 500m);

        AddInvoice(db, sofia, drReyes, today.AddDays(-7), today.AddDays(7),
            [(checkup, "First visit consultation", null, checkup.DefaultPrice, 1)],
            [(today.AddDays(-7), cash, frontDesk, "Partial payment on visit day")], partialPaymentAmount: 250m);

        db.SaveChanges();

        // ---------- Purchases (clinic expenses) ----------
        db.Purchases.AddRange(
            new Purchase { VendorName = "MedSupply PH", Category = PurchaseCategory.Supplies, Description = "Composite resin, gloves, anesthetic cartridges", Amount = 18500m, PurchaseDate = today.AddDays(-45), RecordedBy = admin },
            new Purchase { VendorName = "DentalTech Equipment Co.", Category = PurchaseCategory.Equipment, Description = "Autoclave sterilizer, tabletop", Amount = 85000m, PurchaseDate = today.AddDays(-30), RecordedBy = admin },
            new Purchase { VendorName = "Batangas Electric Co-op", Category = PurchaseCategory.Utilities, Description = "Monthly electricity bill", Amount = 12300m, PurchaseDate = today.AddDays(-15), RecordedBy = admin },
            new Purchase { VendorName = "FixIt Dental Services", Category = PurchaseCategory.Maintenance, Description = "Dental chair hydraulic servicing", Amount = 4500m, PurchaseDate = today.AddDays(-5), RecordedBy = admin },
            new Purchase { VendorName = "MedSupply PH", Category = PurchaseCategory.Supplies, Description = "Sterilization pouches, disposable bibs", Amount = 6200m, PurchaseDate = today.AddDays(-2), RecordedBy = admin }
        );

        // ---------- Stock / inventory ----------
        AddStockItem(db, "Composite Resin (syringe)", "SUP-001", "syringe", 8, 10, 450m, "MedSupply PH", admin, today.AddDays(-45));
        AddStockItem(db, "Local Anesthetic Cartridges", "SUP-002", "box of 50", 40, 20, 1200m, "MedSupply PH", admin, today.AddDays(-45));
        AddStockItem(db, "Disposable Gloves (box)", "SUP-003", "box of 100", 5, 15, 320m, "MedSupply PH", admin, today.AddDays(-2));
        AddStockItem(db, "Dental Burs (assorted)", "SUP-004", "piece", 60, 25, 85m, "DentalTech Equipment Co.", admin, today.AddDays(-30));
        AddStockItem(db, "Sterilization Pouches", "SUP-005", "box of 200", 8, 20, 260m, "MedSupply PH", admin, today.AddDays(-2));
        db.SaveChanges();

        // ---------- Peripherals / equipment ----------
        db.Peripherals.AddRange(
            new Peripheral { Name = "Intraoral Camera #1", SerialNumber = "IOC-2023-001", Location = "Room 1", Status = PeripheralStatus.Active, PurchaseDate = new DateTime(2023, 4, 10), LastMaintenanceDate = today.AddDays(-90) },
            new Peripheral { Name = "Dental X-Ray Unit", SerialNumber = "XRU-2022-014", Location = "Room 2", Status = PeripheralStatus.Active, PurchaseDate = new DateTime(2022, 9, 1), LastMaintenanceDate = today.AddDays(-120) },
            new Peripheral { Name = "Autoclave Sterilizer", SerialNumber = "AUT-2026-002", Location = "Sterilization Room", Status = PeripheralStatus.UnderMaintenance, PurchaseDate = today.AddDays(-30), LastMaintenanceDate = today.AddDays(-5), Notes = "Pressure valve being serviced by FixIt Dental Services." },
            new Peripheral { Name = "Ultrasonic Scaler #1", SerialNumber = "USS-2023-007", Location = "Room 1", Status = PeripheralStatus.Active, PurchaseDate = new DateTime(2023, 11, 20), LastMaintenanceDate = today.AddDays(-60) },
            new Peripheral { Name = "Air Compressor (old unit)", SerialNumber = "CMP-2018-003", Location = "Utility Closet", Status = PeripheralStatus.Retired, PurchaseDate = new DateTime(2018, 2, 15), Notes = "Replaced; kept as backup only." }
        );

        // ---------- Support tickets ----------
        db.SupportTickets.AddRange(
            new SupportTicket { Subject = "Autoclave making unusual noise", Description = "Sterilizer #2 has been rattling during the pressure cycle since this morning.", Priority = SupportTicketPriority.High, Status = SupportTicketStatus.Open, RaisedBy = frontDesk, CreatedDate = today.AddDays(-1) },
            new SupportTicket { Subject = "Billing question — Carlos Garcia", Description = "Patient asked whether his upcoming filling is covered by his HMO.", Priority = SupportTicketPriority.Medium, Status = SupportTicketStatus.InProgress, RaisedBy = frontDesk, AssignedTo = admin, Patient = carlos, CreatedDate = today.AddDays(-2) },
            new SupportTicket { Subject = "Request additional glove stock", Description = "Disposable gloves running low, please expedite reorder.", Priority = SupportTicketPriority.Low, Status = SupportTicketStatus.Resolved, RaisedBy = drCruz, AssignedTo = admin, CreatedDate = today.AddDays(-10), ResolvedDate = today.AddDays(-8) }
        );

        db.SaveChanges();
    }

    /// <summary>Creates an invoice with line items and (optionally partial) payments, computing the
    /// resulting status from what's actually paid.</summary>
    private static void AddInvoice(ClinicDbContext db, Patient patient, User createdBy, DateTime issuedDate, DateTime? dueDate,
        (TreatmentType treatment, string description, int? tooth, decimal unitPrice, int qty)[] lineItems,
        (DateTime date, PaymentMethod method, User recordedBy, string? reference)[] payments,
        decimal? partialPaymentAmount = null)
    {
        var invoice = new Invoice
        {
            Patient = patient,
            CreatedBy = createdBy,
            IssuedDate = issuedDate,
            DueDate = dueDate,
            Notes = null
        };
        foreach (var (treatment, description, tooth, unitPrice, qty) in lineItems)
        {
            invoice.LineItems.Add(new InvoiceLineItem
            {
                TreatmentType = treatment,
                Description = description,
                ToothNumber = tooth,
                UnitPrice = unitPrice,
                Quantity = qty
            });
        }

        decimal total = lineItems.Sum(l => l.unitPrice * l.qty);
        decimal amountPaid = 0m;
        foreach (var (date, method, recordedBy, reference) in payments)
        {
            decimal amount = partialPaymentAmount ?? total;
            invoice.Payments.Add(new Payment
            {
                Date = date,
                Amount = amount,
                PaymentMethod = method,
                RecordedBy = recordedBy,
                ReferenceNumber = reference
            });
            amountPaid += amount;
        }

        invoice.Status = amountPaid <= 0 ? InvoiceStatus.Unpaid
            : amountPaid >= total ? InvoiceStatus.Paid
            : InvoiceStatus.PartiallyPaid;

        db.Invoices.Add(invoice);
    }

    /// <summary>Creates a stock item with an initial stock-in adjustment for its full on-hand quantity.</summary>
    private static void AddStockItem(ClinicDbContext db, string name, string sku, string unit, int quantity,
        int reorderThreshold, decimal unitCost, string supplier, User adjustedBy, DateTime date)
    {
        var item = new StockItem
        {
            Name = name,
            Sku = sku,
            Unit = unit,
            QuantityOnHand = quantity,
            ReorderThreshold = reorderThreshold,
            UnitCost = unitCost,
            Supplier = supplier
        };
        item.Adjustments.Add(new StockAdjustment
        {
            Date = date,
            QuantityChange = quantity,
            Reason = "Initial stock",
            AdjustedBy = adjustedBy
        });
        db.StockItems.Add(item);
    }

    private static void AddTooth(ClinicDbContext db, Patient patient, int fdi, ToothCondition current,
        (DateTime date, User dentist, ProcedureType proc, ToothSurface surface, string notes, ToothCondition after)[] entries)
    {
        var record = new ToothRecord { Patient = patient, ToothNumber = fdi, Condition = current };
        foreach (var e in entries)
        {
            record.History.Add(new ToothHistoryEntry
            {
                Date = e.date,
                Dentist = e.dentist,
                Procedure = e.proc,
                Surface = e.surface,
                Notes = e.notes,
                ConditionAfter = e.after
            });
        }
        db.ToothRecords.Add(record);
    }
}
