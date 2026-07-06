using DentalClinic.Api.Data;
using DentalClinic.Api.Models;
using DentalClinic.Api.Services;
using DentalClinic.Shared;
using Microsoft.EntityFrameworkCore;

if (args.Length < 1)
{
    Console.WriteLine("Usage: VolumeSeed <absolute-path-to-sqlite-db>");
    return 1;
}

string dbPath = args[0];
if (File.Exists(dbPath)) File.Delete(dbPath);
string walPath = dbPath + "-wal", shmPath = dbPath + "-shm";
if (File.Exists(walPath)) File.Delete(walPath);
if (File.Exists(shmPath)) File.Delete(shmPath);

var rng = new Random(42);
var sw = System.Diagnostics.Stopwatch.StartNew();

string[] FirstNames = ["Juan", "Liza", "Carlos", "Sofia", "Miguel", "Ana", "Jose", "Maria", "Pedro", "Rosa",
    "Antonio", "Elena", "Ramon", "Teresa", "Fernando", "Isabel", "Ricardo", "Carmen", "Manuel", "Luz",
    "Eduardo", "Gloria", "Roberto", "Angelica", "Francisco", "Corazon", "Alfredo", "Divina", "Ernesto", "Marites"];
string[] LastNames = ["Dela Cruz", "Manalo", "Garcia", "Ramos", "Torres", "Santos", "Reyes", "Cruz", "Bautista", "Ocampo",
    "Mercado", "Aquino", "Del Rosario", "Villanueva", "Castillo", "Navarro", "Domingo", "Pascual", "Gonzales", "Fernandez"];
int[] FdiToothNumbers = [11, 12, 13, 14, 15, 16, 17, 18, 21, 22, 23, 24, 25, 26, 27, 28,
    31, 32, 33, 34, 35, 36, 37, 38, 41, 42, 43, 44, 45, 46, 47, 48];
string[] AppointmentReasons = ["Checkup", "Cleaning", "Filling", "Root canal follow-up", "Extraction", "Whitening consult", "X-ray", "Crown fitting", "First visit"];
string[] Vendors = ["MedSupply PH", "DentalTech Equipment Co.", "Batangas Electric Co-op", "FixIt Dental Services"];

var options = new DbContextOptionsBuilder<ClinicDbContext>()
    .UseSqlite($"Data Source={dbPath}")
    .Options;

using var db = new ClinicDbContext(options);
db.Database.EnsureCreated();
db.ChangeTracker.AutoDetectChangesEnabled = false;
using var tx = db.Database.BeginTransaction();

Console.WriteLine("Seeding users...");
var admin = new User { Username = "admin", PasswordHash = PasswordHasher.Hash("admin123"), FullName = "System Admin", Role = UserRole.Admin, IsActive = true };
var dentists = Enumerable.Range(1, 6).Select(i => new User { Username = $"dentist{i}", PasswordHash = PasswordHasher.Hash("dentist123"), FullName = $"Dr. {FirstNames[i % FirstNames.Length]} {LastNames[i % LastNames.Length]}", Role = UserRole.Dentist, IsActive = true }).ToList();
var hygienists = Enumerable.Range(1, 2).Select(i => new User { Username = $"hygienist{i}", PasswordHash = PasswordHasher.Hash("hygienist123"), FullName = $"{FirstNames[i]} {LastNames[i]}", Role = UserRole.Hygienist, IsActive = true }).ToList();
var receptionists = Enumerable.Range(1, 4).Select(i => new User { Username = $"reception{i}", PasswordHash = PasswordHasher.Hash("reception123"), FullName = $"{FirstNames[i + 10]} {LastNames[i + 10]}", Role = UserRole.Receptionist, IsActive = true }).ToList();
db.Users.Add(admin);
db.Users.AddRange(dentists);
db.Users.AddRange(hygienists);
db.Users.AddRange(receptionists);
db.SaveChanges();
db.ChangeTracker.Clear();
var dentistIds = dentists.Select(d => d.Id).ToList();
var staffIds = new[] { admin.Id }.Concat(dentistIds).Concat(hygienists.Select(h => h.Id)).Concat(receptionists.Select(r => r.Id)).ToList();
int adminId = admin.Id;

Console.WriteLine("Seeding reference data (treatment types, payment methods)...");
var treatmentTypes = new List<TreatmentType>
{
    new() { Name = "Consultation / Checkup", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.Checkup, DefaultPrice = 500m },
    new() { Name = "Dental Cleaning", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.Cleaning, DefaultPrice = 800m },
    new() { Name = "Composite Filling", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.Filling, DefaultPrice = 1500m },
    new() { Name = "Tooth Extraction", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.Extraction, DefaultPrice = 2000m },
    new() { Name = "Root Canal Treatment", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.RootCanal, DefaultPrice = 8000m },
    new() { Name = "Porcelain Crown", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.Crown, DefaultPrice = 12000m },
    new() { Name = "Teeth Whitening", Category = TreatmentCategory.Cosmetic, LinkedProcedure = ProcedureType.Whitening, DefaultPrice = 5000m },
    new() { Name = "Dental Implant", Category = TreatmentCategory.Cosmetic, LinkedProcedure = ProcedureType.Implant, DefaultPrice = 45000m },
    new() { Name = "Digital X-Ray", Category = TreatmentCategory.Medical, LinkedProcedure = ProcedureType.XRay, DefaultPrice = 350m },
};
db.TreatmentTypes.AddRange(treatmentTypes);
var paymentMethods = new List<PaymentMethod>
{
    new() { Name = "Cash", IsActive = true },
    new() { Name = "Card", IsActive = true },
    new() { Name = "GCash", IsActive = true },
    new() { Name = "Insurance", IsActive = true },
    new() { Name = "Bank Transfer", IsActive = true },
};
db.PaymentMethods.AddRange(paymentMethods);
db.SaveChanges();
db.ChangeTracker.Clear();
var treatmentTypeIds = treatmentTypes.Select(t => t.Id).ToList();
var paymentMethodIds = paymentMethods.Select(p => p.Id).ToList();

const int patientCount = 20_000;
const int appointmentCount = 150_000;
const int invoiceCount = 80_000;
var horizonStart = DateTime.Today.AddYears(-8);
var horizonEnd = DateTime.Today.AddMonths(3);

Console.WriteLine($"Seeding {patientCount:N0} patients...");
var patientIds = new List<int>(patientCount);
for (int batchStart = 0; batchStart < patientCount; batchStart += 2000)
{
    int batchSize = Math.Min(2000, patientCount - batchStart);
    var batch = new List<Patient>(batchSize);
    for (int i = 0; i < batchSize; i++)
    {
        string first = FirstNames[rng.Next(FirstNames.Length)];
        string last = LastNames[rng.Next(LastNames.Length)];
        batch.Add(new Patient
        {
            FirstName = first,
            LastName = last,
            DateOfBirth = DateTime.Today.AddYears(-rng.Next(5, 85)).AddDays(-rng.Next(365)),
            Phone = $"09{rng.Next(10, 99)}-555-{rng.Next(1000, 9999)}",
            Email = rng.Next(4) == 0 ? null : $"{first.ToLower()}.{last.ToLower()}{batchStart}@example.com",
            Address = $"{rng.Next(1, 999)} {LastNames[rng.Next(LastNames.Length)]} St, Batangas City",
            Allergies = rng.Next(5) == 0 ? "Penicillin" : null,
            InsuranceProvider = rng.Next(3) == 0 ? "PhilHealth" : rng.Next(3) == 0 ? "Maxicare" : null,
        });
    }
    db.Patients.AddRange(batch);
    db.SaveChanges();
    patientIds.AddRange(batch.Select(p => p.Id));
    db.ChangeTracker.Clear();
    Console.WriteLine($"  {patientIds.Count:N0}/{patientCount:N0} patients ({sw.Elapsed:mm\\:ss})");
}

Console.WriteLine("Seeding tooth records + history for a subset of patients...");
int toothRecordTotal = 0, toothHistoryTotal = 0;
for (int batchStart = 0; batchStart < patientIds.Count; batchStart += 2000)
{
    int batchEnd = Math.Min(batchStart + 2000, patientIds.Count);
    var batch = new List<ToothRecord>();
    for (int i = batchStart; i < batchEnd; i++)
    {
        if (rng.Next(100) >= 35) continue; // ~35% of patients have tooth history
        int teethForPatient = rng.Next(1, 3);
        var usedTeeth = new HashSet<int>();
        for (int t = 0; t < teethForPatient; t++)
        {
            int fdi = FdiToothNumbers[rng.Next(FdiToothNumbers.Length)];
            if (!usedTeeth.Add(fdi)) continue;
            var condition = (ToothCondition)rng.Next(1, 9);
            var record = new ToothRecord { PatientId = patientIds[i], ToothNumber = fdi, Condition = condition };
            int entries = rng.Next(1, 3);
            for (int e = 0; e < entries; e++)
            {
                record.History.Add(new ToothHistoryEntry
                {
                    Date = horizonStart.AddDays(rng.Next((horizonEnd - horizonStart).Days)),
                    DentistId = dentistIds[rng.Next(dentistIds.Count)],
                    Procedure = (ProcedureType)rng.Next(0, 11),
                    Surface = (ToothSurface)rng.Next(0, 7),
                    ConditionAfter = condition
                });
            }
            batch.Add(record);
            toothHistoryTotal += entries;
        }
    }
    db.ToothRecords.AddRange(batch);
    db.SaveChanges();
    toothRecordTotal += batch.Count;
    db.ChangeTracker.Clear();
}
Console.WriteLine($"  {toothRecordTotal:N0} tooth records, {toothHistoryTotal:N0} history entries ({sw.Elapsed:mm\\:ss})");

Console.WriteLine($"Seeding {appointmentCount:N0} appointments...");
int appointmentsDone = 0;
for (int batchStart = 0; batchStart < appointmentCount; batchStart += 5000)
{
    int batchSize = Math.Min(5000, appointmentCount - batchStart);
    var batch = new List<Appointment>(batchSize);
    for (int i = 0; i < batchSize; i++)
    {
        var start = horizonStart.AddMinutes(rng.Next(0, (int)(horizonEnd - horizonStart).TotalMinutes));
        start = start.Date.AddHours(8 + rng.Next(9)).AddMinutes(rng.Next(2) * 30);
        var status = start > DateTime.Now
            ? AppointmentStatus.Scheduled
            : rng.Next(100) switch { < 70 => AppointmentStatus.Completed, < 80 => AppointmentStatus.Scheduled, < 90 => AppointmentStatus.Cancelled, _ => AppointmentStatus.NoShow };
        batch.Add(new Appointment
        {
            PatientId = patientIds[rng.Next(patientIds.Count)],
            DentistId = dentistIds[rng.Next(dentistIds.Count)],
            Start = start,
            End = start.AddMinutes(30 + rng.Next(3) * 30),
            Reason = AppointmentReasons[rng.Next(AppointmentReasons.Length)],
            Status = status
        });
    }
    db.Appointments.AddRange(batch);
    db.SaveChanges();
    appointmentsDone += batch.Count;
    db.ChangeTracker.Clear();
    Console.WriteLine($"  {appointmentsDone:N0}/{appointmentCount:N0} appointments ({sw.Elapsed:mm\\:ss})");
}

Console.WriteLine($"Seeding {invoiceCount:N0} invoices with line items + payments...");
int invoicesDone = 0, lineItemsDone = 0, paymentsDone = 0;
for (int batchStart = 0; batchStart < invoiceCount; batchStart += 2000)
{
    int batchSize = Math.Min(2000, invoiceCount - batchStart);
    var invoiceBatch = new List<Invoice>(batchSize);
    var plans = new List<(int lineItemCount, int paidState)>(batchSize); // paidState: 0=unpaid,1=partial,2=paid
    for (int i = 0; i < batchSize; i++)
    {
        var issued = horizonStart.AddMinutes(rng.Next(0, (int)(horizonEnd - horizonStart).TotalMinutes));
        invoiceBatch.Add(new Invoice
        {
            PatientId = patientIds[rng.Next(patientIds.Count)],
            CreatedByUserId = staffIds[rng.Next(staffIds.Count)],
            IssuedDate = issued,
            DueDate = issued.AddDays(14),
            Status = InvoiceStatus.Unpaid // corrected below once totals are known
        });
        plans.Add((rng.Next(1, 4), rng.Next(100) switch { < 60 => 2, < 80 => 1, _ => 0 }));
    }
    db.Invoices.AddRange(invoiceBatch);
    db.SaveChanges();

    var lineItemBatch = new List<InvoiceLineItem>();
    var paymentBatch = new List<Payment>();
    for (int i = 0; i < invoiceBatch.Count; i++)
    {
        var invoice = invoiceBatch[i];
        var (lineItemCount, paidState) = plans[i];
        decimal total = 0m;
        for (int l = 0; l < lineItemCount; l++)
        {
            int ttIdx = rng.Next(treatmentTypeIds.Count);
            decimal unitPrice = treatmentTypes[ttIdx].DefaultPrice;
            lineItemBatch.Add(new InvoiceLineItem
            {
                InvoiceId = invoice.Id,
                TreatmentTypeId = treatmentTypeIds[ttIdx],
                Description = treatmentTypes[ttIdx].Name,
                ToothNumber = rng.Next(2) == 0 ? FdiToothNumbers[rng.Next(FdiToothNumbers.Length)] : null,
                UnitPrice = unitPrice,
                Quantity = 1
            });
            total += unitPrice;
        }

        InvoiceStatus status;
        if (paidState == 0) { status = InvoiceStatus.Unpaid; }
        else if (paidState == 1)
        {
            decimal partial = Math.Round(total * 0.4m, 2);
            paymentBatch.Add(new Payment { InvoiceId = invoice.Id, Date = invoice.IssuedDate, Amount = partial, PaymentMethodId = paymentMethodIds[rng.Next(paymentMethodIds.Count)], RecordedByUserId = staffIds[rng.Next(staffIds.Count)] });
            status = InvoiceStatus.PartiallyPaid;
        }
        else
        {
            paymentBatch.Add(new Payment { InvoiceId = invoice.Id, Date = invoice.IssuedDate, Amount = total, PaymentMethodId = paymentMethodIds[rng.Next(paymentMethodIds.Count)], RecordedByUserId = staffIds[rng.Next(staffIds.Count)] });
            status = InvoiceStatus.Paid;
        }
        invoice.Status = status;
    }
    db.InvoiceLineItems.AddRange(lineItemBatch);
    db.Payments.AddRange(paymentBatch);
    db.SaveChanges();

    invoicesDone += invoiceBatch.Count;
    lineItemsDone += lineItemBatch.Count;
    paymentsDone += paymentBatch.Count;
    db.ChangeTracker.Clear();
    Console.WriteLine($"  {invoicesDone:N0}/{invoiceCount:N0} invoices ({sw.Elapsed:mm\\:ss})");
}

Console.WriteLine("Seeding purchases, stock, peripherals, support tickets...");
var today = DateTime.Today;
for (int i = 0; i < 300; i++)
{
    db.Purchases.Add(new Purchase
    {
        VendorName = Vendors[rng.Next(Vendors.Length)],
        Category = (PurchaseCategory)rng.Next(0, 5),
        Description = "Routine clinic expense",
        Amount = rng.Next(500, 90000),
        PurchaseDate = horizonStart.AddDays(rng.Next((horizonEnd - horizonStart).Days)),
        RecordedByUserId = adminId
    });
}
for (int i = 0; i < 40; i++)
{
    var item = new StockItem
    {
        Name = $"Stock Item {i}",
        Sku = $"SUP-{i:000}",
        Unit = "unit",
        QuantityOnHand = rng.Next(0, 100),
        ReorderThreshold = 15,
        UnitCost = rng.Next(50, 2000),
        Supplier = Vendors[rng.Next(Vendors.Length)]
    };
    item.Adjustments.Add(new StockAdjustment { Date = today.AddDays(-rng.Next(90)), QuantityChange = item.QuantityOnHand, Reason = "Initial stock", AdjustedByUserId = adminId });
    db.StockItems.Add(item);
}
for (int i = 0; i < 30; i++)
{
    db.Peripherals.Add(new Peripheral { Name = $"Equipment {i}", SerialNumber = $"SN-{i:0000}", Location = "Clinic", Status = (PeripheralStatus)rng.Next(0, 3), PurchaseDate = today.AddDays(-rng.Next(1000)) });
}
for (int i = 0; i < 600; i++)
{
    db.SupportTickets.Add(new SupportTicket
    {
        Subject = $"Ticket {i}",
        Description = "Auto-generated volume test ticket",
        Priority = (SupportTicketPriority)rng.Next(0, 4),
        Status = (SupportTicketStatus)rng.Next(0, 4),
        RaisedByUserId = staffIds[rng.Next(staffIds.Count)],
        CreatedDate = today.AddDays(-rng.Next(365))
    });
}
db.SaveChanges();

tx.Commit();
sw.Stop();

Console.WriteLine();
Console.WriteLine($"Done in {sw.Elapsed:mm\\:ss}. DB file: {dbPath} ({new FileInfo(dbPath).Length / 1024.0 / 1024.0:F1} MB)");
Console.WriteLine($"Users={staffIds.Count} Patients={patientIds.Count:N0} ToothRecords={toothRecordTotal:N0} Appointments={appointmentsDone:N0} Invoices={invoicesDone:N0} LineItems={lineItemsDone:N0} Payments={paymentsDone:N0}");
return 0;
