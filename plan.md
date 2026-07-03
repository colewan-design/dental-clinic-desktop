# Dental Clinic Management System — Project Plan

## 1. Overview

A dental clinic management system covering patient records, scheduling, billing, and an interactive tooth chart (odontogram) that lets staff click a tooth and view that tooth's treatment history from previous sessions.

**Chosen stack: Option A — .NET MAUI + ASP.NET Core**
- Frontend: .NET MAUI (C#) — runs on Windows desktop, Android, iOS from one codebase
- Backend: ASP.NET Core Web API (C#)
- Database: SQL Server (or PostgreSQL if cross-platform hosting is preferred)

---

## 2. Core System Modules

| Module | Purpose |
|---|---|
| Patient Management | Demographics, contact info, medical/dental history, allergies, insurance |
| Appointment Scheduling | Calendar view, reminders, recurring visits, dentist availability |
| Interactive Odontogram | Visual, clickable tooth chart (core feature) |
| Treatment Records | Procedures performed, notes, attached X-rays/photos |
| Billing & Invoicing | Treatment costs, payments, insurance claims |
| Prescriptions | Medication history, printable prescriptions |
| Reports/Analytics | Revenue, visit trends, treatment stats |
| User Roles | Dentist, hygienist, receptionist, admin — with permissions |

---

## 3. Interactive Odontogram — Detailed Design

### Tooth numbering system
- **FDI (ISO) system**: 11–48 (international standard, 2-digit)
- **Universal Numbering System**: 1–32 (common in the US)
- Recommendation: support both, with one set as the default and a toggle in settings (region-configurable).

### Interaction flow
1. Staff opens a patient's profile → sees a visual chart of 32 adult teeth (with a toggle for primary/pediatric teeth).
2. Each tooth is a clickable SVG shape, color-coded by current condition (healthy, filled, crowned, missing, needs extraction, etc.).
3. Clicking a tooth opens a side panel/modal showing:
   - Current status/condition
   - **History timeline** — every past session/procedure recorded for that specific tooth
   - Attached notes, X-rays, or photos from those visits
   - Option to add a new entry for the current session

### Data model

```
Patient
 └── ToothRecord (one per tooth number, per patient)
      └── ToothHistoryEntry (one per visit/session affecting that tooth)
           - date
           - dentist_id
           - procedure_type (filling, extraction, root canal, etc.)
           - notes
           - attached_files (x-ray/photo references)
           - tooth_surface (optional: mesial, distal, occlusal, etc.)
```

Clicking tooth #14 filters `ToothHistoryEntry` records by tooth number + patient ID, producing the "click a tooth, see past sessions" behavior.

---

## 4. System Architecture

```
Client app (.NET MAUI — Windows desktop / Android / iOS)
 ├── Interactive odontogram module (clickable tooth chart, per-tooth history view)
 └── Other modules (scheduling, billing, records, patient profiles, reports)
        │  API calls (HTTPS/REST)
        ▼
Backend API server (ASP.NET Core)
 ├── Auth & user roles (JWT-based)
 ├── Business logic (patients, appointments, treatments)
 └── File storage link (X-rays, photos → blob storage or local file server)
        │  Queries (Entity Framework Core)
        ▼
Database (SQL Server / PostgreSQL)
 ├── Patients
 ├── Tooth records + history
 └── Appointments
```

---

## 5. Tech Stack Details (Option A)

- **Frontend**: .NET MAUI (C#, XAML) — shared UI logic across Windows desktop and mobile
- **Backend**: ASP.NET Core Web API (C#), Entity Framework Core as ORM
- **Database**: SQL Server (native fit for Windows-based deployment) or PostgreSQL if you want cross-platform hosting flexibility
- **Odontogram rendering**: SVG-based tooth shapes rendered in the MAUI UI, bound to tooth IDs with click/tap handlers
- **File storage**: Azure Blob Storage (cloud) or local file server (on-prem clinic setup) for X-rays/photos
- **Auth**: JWT-based authentication with role-based access control (dentist, hygienist, receptionist, admin)

---

## 6. Development Roadmap

**Phase 1 — Foundation (2–3 weeks)**
- Patient management (CRUD, search)
- Authentication & role-based access
- Basic appointment scheduling

**Phase 2 — Core Dental Feature (3–4 weeks)**
- Build the odontogram UI (32-tooth SVG layout, click states)
- Tooth history data model + API endpoints
- Click-to-view-history panel with timeline

**Phase 3 — Treatment & Records (2–3 weeks)**
- Treatment entry forms tied to specific teeth
- File/image attachments (X-rays, photos) per tooth entry
- Prescription module

**Phase 4 — Business Features (2 weeks)**
- Billing/invoicing
- Reports and analytics dashboard

**Phase 5 — Polish & Deployment**
- Offline support (important for clinic PCs with unreliable internet)
- Backup/export functionality
- Testing across desktop/mobile

---

## 7. Open Items / Next Steps

- [ ] Finalize tooth numbering default (FDI vs Universal) based on target region
- [ ] Decide on cloud vs on-prem hosting for database and file storage
- [ ] Design full database schema (ERD) for all modules
- [ ] Prototype the clickable tooth chart (SVG coordinates + tap handling in MAUI)
- [ ] Define offline-sync strategy for clinics with unreliable internet