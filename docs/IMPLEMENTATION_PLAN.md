# College Management System (CMS) - Master Implementation Plan & Delivery Playbook

**Document Version:** `2.0` (Industry-Standard Architecture, Integration & Delivery Baseline)
**Baseline PRD/BRD:** `CMS-PRD-BRD-001` v1.0 ([PRD_BASELINE_CMS-PRD-BRD-001.md](PRD_BASELINE_CMS-PRD-BRD-001.md))
**Target Repository:** `https://github.com/Sailen-Mondal/College-Management-System.git` (SHA-1)
**Local Workspace:** `D:\Repos\CollegeManagementSystem`
**Engineering Team:** Sailen Mondal (`Sailen-Mondal`) & Anushka Das (`Anuskadas564`)

---

## 1. Locked Decisions & Approved Change Requests (PRD Section 20)

1. **Runtime Stack (`Option 1B` / `CR #4`):**
   - `CMS.Web`: **ASP.NET MVC 5 (`.NET Framework 4.8`)** — thin presentation BFF only, zero direct DB connections.
   - `CMS.Models`: **`.NET Standard 2.0`** — pure dependency-free POCOs (zero NuGet packages, no `DateOnly`/`TimeOnly`).
   - `CMS.Api`, `CMS.Business`, `CMS.DataAccess`, `CMS.Worker`, `CMS.Tests`: **`.NET 10.0 LTS`** (replaces EoL `.NET 8`, supported through `2028-11-14`; compiles cleanly on `.NET 10` SDK in CI and `.NET 11` SDK + `.NET 10` runtime locally).
2. **UI Framework (`Decision D-01`):**
   - **100% Bootstrap 5.3.x + `cms-liquid-glass.css`** across both internal ERP and public admissions/portal. No Tailwind CSS.
3. **Reporting & PDFs (`CR #1`):**
   - **ClosedXML (MIT)** for Excel exports (with formula-injection sanitization and explicit column widths/fallback fonts for Linux containers) + **QuestPDF** behind `IPdfDocumentRenderer` *(client/vendor must meet `< $1M` USD/year non-government Community License terms; otherwise swap renderer implementation behind `IPdfDocumentRenderer` cleanly)*.
4. **Academic Year Lifecycle (`CR #2`):**
   - Status-driven concurrent years (`Draft`, `AdmissionsOpen`, `AcademicActive`, `Closing`, `Archived`) so May–July admissions never deadlock active exams/fee reconciliation.
5. **Serilog SQL Isolation (`CR #3`):**
   - `Serilog.Sinks.MSSqlServer` uses `SqlBulkCopy` requiring `SELECT, INSERT` on `[logging].[AppLogs]` via dedicated `cms_log_writer` login (or custom batched TVP SP `logging.usp_LOG_AppLogs_BulkInsert`), keeping `cms_app` strictly `EXECUTE`-only on Stored Procedures.
6. **Low-Attendance Alert Hysteresis (`4B`):**
   - Default cooldown of **`168 hours` (7 days)** per student per subject in `att.AttendanceThresholdAlerts`.
7. **Free UAT Hosting (Zero Credit Card):**
   - **MonsterASP.NET Free** (`CMS.Web` + 1 GB SQL DB) + **Render Free** (`CMS.Api`), with `CMS.Worker` supporting an on-demand / low-frequency mode (`Outbox:RunEmbeddedInApi` or authenticated drain trigger) so free CPU/SQL limits are never exhausted.
   - *(Production SLA Note: No 100% free tier meets PRD `NFR-02`/`NFR-03` 1,500-concurrent-user / 99.5% uptime SLA; licensed Windows IIS + SQL Server or paid Azure is required for Go-Live.)*
8. **Phase 0 Build & Resilience Safeguards:**
   - Guard modern MSBuild flags in `Directory.Build.props` using `Condition="'$(UsingMicrosoftNETSdk)' == 'true'"` so legacy `.NET 4.8` `CMS.Web.csproj` builds cleanly.
   - Use classic `CollegeManagementSystem.sln` (not `.slnx`) to avoid SSDT `.sqlproj` `vs-solutionpersistence` build-flag bugs.
   - Include friendly Liquid Glass `403/404/500` error pages, a 2-minute session-expiry countdown modal (protecting faculty marks entry), and non-prod-only `Seed:DemoDataset` realistic Indian seed data.
   - Defer Playwright E2E (`CMS.Tests.E2E`) to **Sprint 5 / Phase 6** when UI flows are complete; keep Phase 0 fast with `CMS.Tests` (xUnit).

---

## 2. End-to-End Architecture & How Everything Comes Together

### 2.1 Runtime Request, Auth & Data Flow

```text
Browser (Desktop / Mobile 360px-1920px)
  |  HTTPS (Same-Origin Razor HTML + AJAX to CMS.Web only; never holds JWT)
  v
CMS.Web (.NET Framework 4.8, ASP.NET MVC 5 BFF)
  |-- OWIN Cookie Auth (HttpOnly, Secure, SameSite=Lax; holds opaque SessionId ONLY)
  |-- SingleFlightTokenDelegatingHandler (per-session SemaphoreSlim refresh lock +
  |     ServicePointManager ConnectionLeaseTimeout=120s + TLS 1.2 + X-Correlation-ID)
  |-- Zero direct SqlConnection or business logic
  |  HTTPS REST (/api/v1/*) with Bearer JWT + Correlation ID
  v
CMS.Api (.NET 10.0 LTS Web API)
  |-- JWT Auth + 15s refresh-rotation grace window + Policy RBAC + ICurrentUserContext
  |-- FluentValidation -> RFC 7807 ProblemDetails inside ApiEnvelope<T> (camelCase JSON)
  |-- Serilog -> [logging].[AppLogs] (cms_log_writer) + HealthChecks (/health/live, /ready)
  v
CMS.Business (.NET 10.0 LTS)
  |-- Domain rules: Quota waterfall, CGPA, 3-tier Hall Ticket gate, 4-way TT clash,
  |     Razorpay raw-byte HMAC, DPDP Two-Tier anonymization, ClosedXML + IPdfDocumentRenderer
  |-- IAuditService (writes audit diffs) + INotificationDispatcher (enqueues to Outbox)
  v
CMS.DataAccess (.NET 10.0 LTS)
  |-- ISqlHelper / SqlHelper (Microsoft.Data.SqlClient) + SqlDataRecord TVPs
  |-- Executes Stored Procedures ONLY (<schema>.usp_<MOD>_<Entity>_<Action>)
  v
CMS.Database (SQL Server 2019+ / Azure SQL - Sql150)
  |-- Least privilege: cms_app (EXECUTE SPs only), cms_log_writer (AppLogs only), cms_migrator (deploy)
  |-- RCSI + Snapshot Isolation + Query Store + Always Encrypted (Aadhaar/PAN/Bank + HMAC blind index)
  |-- Yearly partitioned [audit].[AuditLog] (7-year retention)
  ^
  |  Polls via SP: comm.usp_COM_OutboxJob_ClaimBatch (UPDLOCK, READPAST)
CMS.Worker (.NET 10.0 LTS Outbox Host)
  |-- Sends Email (Brevo/SMTP) & SMS (Sandbox / DLT MSG91), <75% cooldown alerts,
  |     async Razorpay PDF receipts, and bulk grade cards
```

### 2.2 Cross-Layer Integration Guarantees (Zero Ambiguity)

1. **Auth & Session Bridge (`.NET 4.8` <-> `.NET 10`):**
   - Browser logs in on `CMS.Web` -> `CMS.Web` forwards credentials to `CMS.Api` `POST /api/v1/auth/login`.
   - `CMS.Api` verifies PBKDF2/BCrypt password hash, handles 5-attempt lockout & optional 2FA OTP, stores the `(SessionId, RefreshTokenHash, AccessExpiry, DeviceInfo)` record in `[auth].[UserSessions]`, and returns `SessionId`, `AccessToken` (15–30 min JWT), and `RefreshToken`.
   - `CMS.Web` sets a tiny **OWIN opaque cookie** containing ONLY `SessionId` + user display claim (never hits the browser ~4 KB cookie truncation limit). `SingleFlightTokenDelegatingHandler` caches the active JWT briefly in memory and calls `POST /api/v1/auth/refresh` under a per-session `SemaphoreSlim` lock; `CMS.Api` keeps a 15-second rotated-token grace window so parallel AJAX calls never trigger false reuse logout.
2. **Record-Level Ownership (IDOR Prevention):**
   - Every authenticated request populates `ICurrentUserContext` (`UserId`, `RoleCodes`, `DepartmentId`, `StudentId`, `FacultyId`, `WardStudentIds`).
   - Protected business services and SPs enforce ownership checks (e.g., Faculty sees only allocated sections; Parent accesses only mapped `ParentStudentMap` wards; Student sees only own fees/results).
3. **File Upload & Malware Pipeline (`FR-ADM-02`):**
   - `CMS.Web` enforces multipart limits slightly above 2 MB (`maxAllowedContentLength` ~5 MB) so `CMS.Api` returns clean RFC 7807 `ProblemDetails` instead of IIS 404.13.
   - `CMS.Api` / `CMS.Business` verifies file magic bytes (not extension/MIME alone), scans via `IAntivirusScanner` (`AMSI` on Windows / `ClamAV` optional on Linux), re-encodes images, and stores files outside the web root with random GUID names.
4. **Financial & Webhook Atomicity (`FR-FEE-04/05/08`):**
   - `POST /api/v1/fees/webhooks/razorpay` reads **raw request bytes** before JSON parsing to validate `X-Razorpay-Signature` HMAC-SHA256, checks `ProcessedWebhooks` (`X-Razorpay-Event-Id`), atomically updates pending demand (`WHERE Status = 'PENDING'`), responds `200 OK` within `< 5s`, and enqueues PDF receipt generation into `[comm].[OutboxJobs]`.
   - Counter receipts generate numbers via FY-scoped SQL `SEQUENCE`; bounced cheques issue contra reversals (never deleted) and keep Hall Ticket fee-eligibility blocked until cleared.

### 2.3 Solution Architecture (8 Projects in `CollegeManagementSystem.sln`)

| Solution Folder | Project | Target Framework | Responsibility & Strict Guardrails |
| :--- | :--- | :--- | :--- |
| `01_Presentation` | `CMS.Web` | `.NET Framework 4.8` | 14 MVC Areas (`Area_<Module>_*` XML blocks), OWIN opaque cookie + `SingleFlightTokenDelegatingHandler`, Bootstrap 5.3 + Liquid Glass, 5 A4 `@media print` views. Zero SQL refs. |
| `02_Api_And_Core` | `CMS.Api` | `.NET 10.0` | `/api/v1/` REST controllers, JWT + refresh rotation, RBAC + ownership guards, FluentValidation, `ProblemDetails`, Swagger (non-prod), Serilog, 14 `Add<Module>Module()` hooks. |
| `02_Api_And_Core` | `CMS.Business` | `.NET 10.0` | Domain logic across all 14 modules, ClosedXML (MIT), QuestPDF behind `IPdfDocumentRenderer`, TallyPrime XML, DPDP Two-Tier erasure. |
| `02_Api_And_Core` | `CMS.DataAccess` | `.NET 10.0` | `ISqlHelper` / `SqlHelper` (`Microsoft.Data.SqlClient`), `SqlDataRecord` TVPs, repositories calling `usp_*` SPs ONLY. Zero EF/Dapper/inline SQL. |
| `02_Api_And_Core` | `CMS.Models` | `.NET Standard 2.0` | Pure POCOs, enums, `SecurityConstants`, `ApiEnvelope<T>`, `PagedResult<T>`. **Zero NuGet packages** (`DateTime`/`DateTimeOffset` only; no `DateOnly`/`TimeOnly`). |
| `02_Api_And_Core` | `CMS.Worker` | `.NET 10.0` | Outbox worker polling `comm.usp_COM_OutboxJob_ClaimBatch` (with free-tier embedded/on-demand drain mode for UAT). |
| `03_Database` | `CMS.Database` | Classic SSDT `.sqlproj` | `Sql150` target, 15 `Schema_*` `<ItemGroup>` blocks + `PostDeployment_Seeds` (`<None>`), `RCSI` + `Snapshot` + `Query Store`, TDE + `Always Encrypted` + HMAC blind index, partitioned `audit.AuditLog`. |
| `04_Tests` | `CMS.Tests` | `.NET 10.0` (xUnit + Moq) | Unit tests (`>= 70%` `CMS.Business` coverage), `WebApplicationFactory` API contract tests, LocalDB `.dacpac` SP integration tests. *(Add `CMS.Tests.E2E` Playwright in Sprint 5/Phase 6.)* |

### 2.4 Build & Tooling Compatibility Rules

- **Full Solution Build:** Use **Visual Studio 2022/2026** or **`MSBuild.exe CollegeManagementSystem.sln -restore`** (classic SSDT `.sqlproj` and `.NET 4.8` `CMS.Web` require MSBuild; do **not** run `dotnet build CollegeManagementSystem.sln`).
- **NuGet Restore:** Run `nuget restore CollegeManagementSystem.sln` (in CI) or `MSBuild.exe CollegeManagementSystem.sln -t:Restore -p:RestorePackagesConfig=true` locally so `CMS.Web` `packages.config` and `.NET 10` `PackageReference` restore together.
- **Test Execution:** Run `dotnet test CMS.Tests/CMS.Tests.csproj` (pure `.NET 10` dependency graph, independent of `.sqlproj`).
- **No SDK Pin Lock-In:** Do not pin `global.json` to `11.0.100`; keep `TargetFramework` at `net10.0` so both GitHub Actions (`.NET 10 SDK`) and Sailen's workstation (`.NET 11 SDK` + `.NET 10.0.15` runtime) compile and run seamlessly.

---

## 3. UI/UX Standards (Apple White Translucent Liquid Glass)

- **Chrome Only:** Apply translucent white glass (`blur(18px) saturate(180%)`, `--cms-glass-chrome-bg`, specular rim highlight) ONLY to sticky navbar, collapsible RBAC sidebar, breadcrumb pill, `Ctrl+K` command palette, floating KPI cards, drawers, and login/public hero. **Never stack glass on glass.**
- **Dense ERP Grids = Solid `#FFFFFF`:** DataTables grids, 60–120 student Attendance (`P/A/L/O` keyboard toggles) & Marks (`Enter` vertical nav) sheets (`paging: false` with sticky headers), and admission forms stay crisp opaque white.
- **WCAG 2.1 AA Contrast:** Text uses `#0F172A`, `#334155`, `#475569` only; `#64748B` is strictly for input borders on `#FFFFFF` (never text on glass). Pair all status badges with monochrome SVGs (zero emojis).
- **Mobile, Safari & Print Safety:** Max `<= 3` simultaneous `backdrop-filter` elements per viewport; `12px` blur + offcanvas sidebar on `< 768px`; 3-way fallback (`prefers-reduced-transparency`, `prefers-contrast: more`, and persisted `.cms-solid-surface` toggle); crisp A4 `@media print` reset hiding nav/sidebar/DT controls.
- **Session & Error Safety:** Provide Liquid Glass `403`, `404`, and `500` views plus a 2-minute session-expiry countdown modal so faculty never lose unsaved marks/attendance data.

---

## 4. Team Ownership Matrix (Who Does Which Part)

### 4.1 Permanent 7 + 7 Module Ownership Split

| # | Module (PRD Sec 7) | DB Schema & `.sqlproj` Label | MVC Area & `.csproj` Label | Seed Script (`Seeds\`) | API Module Hook (`CMS.Api/Modules/`) | Owner |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | Auth, RBAC & Users (7.1) | `auth` / `Schema_auth` | `Areas/Auth` / `Area_Auth_*` | `01_Auth_Seed.sql` | `AuthModuleExtensions.cs` | **Sailen** |
| 2 | Master Data & Config (7.2) | `mst` / `Schema_mst` | `Areas/MasterData` / `Area_MasterData_*` | `02_MasterData_Seed.sql` | `MasterDataModuleExtensions.cs` | **Anushka** |
| 3 | Admissions (7.3) | `adm` / `Schema_adm` | `Areas/Admissions` / `Area_Admissions_*` | `03_Admissions_Seed.sql` | `AdmissionsModuleExtensions.cs` | **Sailen** |
| 4 | Student Info System (7.4) | `sis` / `Schema_sis` | `Areas/Students` / `Area_Students_*` | `04_SIS_Seed.sql` | `StudentsModuleExtensions.cs` | **Sailen** |
| 5 | Faculty & Staff (7.5) | `fac` / `Schema_fac` | `Areas/Faculty` / `Area_Faculty_*` | `05_Faculty_Seed.sql` | `FacultyModuleExtensions.cs` | **Anushka** |
| 6 | Timetable (7.6) | `tt` / `Schema_tt` | `Areas/Timetable` / `Area_Timetable_*` | `06_Timetable_Seed.sql` | `TimetableModuleExtensions.cs` | **Anushka** |
| 7 | Attendance (7.7) | `att` / `Schema_att` | `Areas/Attendance` / `Area_Attendance_*` | `07_Attendance_Seed.sql` | `AttendanceModuleExtensions.cs` | **Anushka** |
| 8 | Exams & Results (7.8) | `exam` / `Schema_exam` | `Areas/Exams` / `Area_Exams_*` | `08_Exams_Seed.sql` | `ExamsModuleExtensions.cs` | **Sailen** |
| 9 | Fees & Finance (7.9) | `fee` / `Schema_fee` | `Areas/Fees` / `Area_Fees_*` | `09_Fees_Seed.sql` | `FeesModuleExtensions.cs` | **Sailen** |
| 10 | Library (7.10) | `lib` / `Schema_lib` | `Areas/Library` / `Area_Library_*` | `10_Library_Seed.sql` | `LibraryModuleExtensions.cs` | **Anushka** |
| 11 | Hostel & Transport (7.11) | `ht` / `Schema_ht` | `Areas/HostelTransport` / `Area_HostelTransport_*` | `11_HostelTransport_Seed.sql` | `HostelTransportModuleExtensions.cs` | **Anushka** |
| 12 | Communication & Outbox (7.12) | `comm` / `Schema_comm` | `Areas/Communication` / `Area_Communication_*` | `12_Communication_Seed.sql` | `CommunicationModuleExtensions.cs` | **Anushka** |
| 13 | Student & Parent Portal (7.13) | `sis` (`POR_*`) / `Schema_sis` | `Areas/Portal` / `Area_Portal_*` | `13_Portal_Menu_Seed.sql` | `PortalModuleExtensions.cs` | **Sailen** |
| 14 | Reports, Audit & DPDP (7.14) | `audit`, `logging` / `Schema_audit`, `Schema_logging` | `Areas/Reports` / `Area_Reports_*` | `14_ReportsAudit_Menu_Seed.sql` | `ReportsModuleExtensions.cs` | **Sailen** |

### 4.2 Shared & Frozen Infrastructure Ownership (Conflict Prevention)

| Shared Component | Phase 0 Build | Post-Freeze Owner & Change Protocol |
| :--- | :--- | :--- |
| `CollegeManagementSystem.sln`, `Directory.Build.props`, `.github/`, `scripts/` | **Joint (Sailen leads setup)** | **Frozen.** Updates only via tiny `<150-line` `contract/<topic>` PR approved by both developers. |
| `CMS.Models/Common/`, `CMS.DataAccess/Core/`, `CMS.Business/Common/`, `CMS.Api/Program.cs` | **Joint (Sailen leads setup)** | **Frozen.** New shared interfaces/DTOs land in a dedicated `contract/<topic>` PR before feature branches depend on them. |
| `CMS.Web/Views/Shared/`, `cms-liquid-glass.css`, `RouteConfig.cs`, `BundleConfig.cs` | **Joint (Anushka leads UI shell)** | **Anushka** maintains shared Liquid Glass shell via PR reviewed by Sailen. `_SidebarMenu.cshtml` is 100% DB-driven (`auth.MenuItems`) so feature PRs never touch `_Layout.cshtml`. |
| `CMS.Database/Scripts/PostDeployment/Script.PostDeployment.sql` | **Joint** | **Frozen manifest** (`:r .\Seeds\NN_<Module>.sql`). Each developer edits only their own numbered seed file using idempotent `MERGE` statements. |
| `docs/AGENT_SYNC_BOARD.md` | **Joint** | **Conflict-free partitioned board.** Sailen's agent edits strictly `Section 2`; Anushka's agent edits strictly `Section 3`; frozen buffer divider never edited. |

---

## 5. Sprint-by-Sprint Roadmap, Cross-Module Contracts & Delivery Plan

### Phase 0: Foundation & Skeleton Freeze (Week 1)
- **Joint Deliverables:**
  - Create `CollegeManagementSystem.sln` + 8 projects + `Directory.Build.props`.
  - Partition `CMS.Web.csproj` into 14 `Area_<Module>_*` XML blocks; freeze `RouteConfig.cs`, `BundleConfig.cs`, `_Layout.cshtml`, `cms-liquid-glass.css`, 403/404/500 pages, 2-min session countdown modal, and `SingleFlightTokenDelegatingHandler`.
  - Freeze `CMS.Api/Program.cs` with all 14 `Add<Module>Module()` stubs, Swagger, Serilog, `X-Correlation-ID`, global `ProblemDetails`, and `/health/live` + `/health/ready`.
  - Create `CMS.DataAccess/Core/SqlHelper.cs` + `TvpBuilder.cs`; create `CMS.Business/Common/` abstractions (`ICurrentUserContext`, `IPdfDocumentRenderer`, `IExcelExporter`, `IAuditService`, `IFileStorageService`, `IAntivirusScanner`).
  - Create `CMS.Database.sqlproj` with 15 `Schema_*` blocks, RCSI/Query Store database settings, `[logging].[AppLogs]`, partitioned `[audit].[AuditLog]`, `Script.PostDeployment.sql`, and 14 stub `Seeds\*.sql` (`<None>`).
  - Add `scripts/verify-guardrails.ps1`, `scripts/sync-local-db.ps1`, `.github/workflows/ci.yml`, `.github/PULL_REQUEST_TEMPLATE.md`, and `*.Secrets.config.example` / `appsettings.Local.json.example`.
- **Exit Gate:** Tag **`v0.1-foundation-freeze`** pushed to `main`; CI green; Anushka clones `D:\Repos\CollegeManagementSystem`, runs `sync-local-db.ps1`, and builds cleanly.

### Sprint 1: Core Security, Master Data & Outbox Engine (Weeks 2–4)
- **Sailen (`#1 Auth` + `#14 Audit/Logging Core`):**
  - `FR-AUTH-01..08`: PBKDF2/BCrypt login, `[auth].[Users]`, `[auth].[Roles]`, `[auth].[RolePermissions]`, `[auth].[MenuItems]`, `[auth].[UserSessions]` JWT + refresh rotation (15s grace window), 5-attempt lockout, password reset OTP, admin user/role CRUD, 2FA OTP for Admin/Accountant/Exam Controller, logout-all-devices.
  - `FR-RPT-04`: `[audit].[AuditLog]` write/query SPs + Audit Log Viewer UI.
- **Anushka (`#2 Master Data` + `#12 Outbox Core` + UI Shell Polish):**
  - `FR-MST-01..05`: `[mst].[AcademicYears]` (CR #2 states: `Draft`, `AdmissionsOpen`, `AcademicActive`, `Closing`, `Archived`), Departments, Programs, Subjects/Courses, Regulations, Grading Schemes, Sections/Batches, Fee Heads, Holidays, Institution Profile, Excel bulk import with validation report.
  - `FR-COM-02` (backend): `[comm].[OutboxJobs]`, `[comm].[NotificationTemplates]`, `comm.usp_COM_OutboxJob_ClaimBatch`, `INotificationDispatcher`, `CMS.Worker` (+ free-tier embedded drain mode), Brevo SMTP + In-App SMS Sandbox.
- **Cross-Module Integration Gate (`v0.2-sprint1-contracts`):**
  - Sailen publishes `ICurrentUserContext` & `auth.usp_AUTH_Menu_GetByUser`.
  - Anushka publishes `mst` lookup tables/SPs & `INotificationDispatcher`.

### Sprint 2: Admissions, Student Information System, Faculty & Timetable (Weeks 5–8)
- **Sailen (`#3 Admissions` + `#4 SIS`):**
  - `FR-ADM-01..08`: Public Liquid Glass application portal, magic-byte + AMSI `<=2 MB` uploads, Razorpay app fee, scrutiny workflow, Open-first vertical/horizontal quota waterfall + merit seat-matrix simulator, UGC refund slabs, auto-enrol into SIS.
  - `FR-STU-01..06`: Unique Enrolment/Roll No., 12-digit APAAR/ABC ID validation, Always Encrypted (`Aadhaar`/`PAN`/`Bank` + HMAC blind index), search/filters, bulk promotion/detain, Student 360 workspace shell, QuestPDF ID card / Bonafide / TC / Character certificates.
- **Anushka (`#5 Faculty & Staff` + `#6 Timetable`):**
  - `FR-FAC-01..06`: Employee profiles, HOD subject allocation per section/semester, leave apply/approve + balance, weekly workload report, payroll monthly export, anonymous student feedback.
  - `FR-TT-01..04`: Periods/slots, rooms/labs, Lab Batch A/B/C splits, 4-way clash detection (faculty, room, section, open-elective student), QuestPDF timetable export, substitute assignment for faculty on leave.
- **Cross-Module Integration Gate (`v0.3-sprint2-contracts`):**
  - `adm` calls `sis.usp_SIS_Student_CreateFromAdmission` (cross-module service contract).
  - `tt` consumes `fac` subject allocations & approved leaves.

### Sprint 3: Fees & Finance + Attendance Operations (Weeks 9–12)
- **Sailen (`#9 Fees & Finance`):**
  - `FR-FEE-01..08`: Program/term fee structures, installment demands, concessions/scholarships approval, Razorpay raw-byte HMAC webhook + `ProcessedWebhooks` idempotency + excess credit queue, FY `SEQUENCE` counter receipts (cash/cheque/DD), cheque clearance state machine + bounce penalty contra entries, late fine rules, refunds, TallyPrime pre-flight validator + `REMOTEID` XML export, collection/defaulter reports.
- **Anushka (`#7 Attendance`):**
  - `FR-ATT-01..06`: Timetable-linked period roll-call (`P/A/L/O` keyboard shortcuts), configurable same-day edit window + HOD override audit, subject/overall `%` auto-calc, `<75%` alerts via `INotificationDispatcher` with **168-hour cooldown** (`att.AttendanceThresholdAlerts`), biometric CSV/DB 60s-debounce import, daily absentee / monthly register / shortage / condonation reports.
- **Cross-Module Integration Gate (`v0.4-sprint3-contracts`):**
  - Sailen publishes `IFeeDuesGateway` (`fee.usp_FEE_StudentEligibility_GetStatus` — blocks Hall Tickets on uncleared cheques or overdue dues).
  - Anushka publishes `IAttendanceEligibilityReader` (`att.usp_ATT_ExamEligibility_GetSummary` — returns `>=75%` Eligible, `65-74.99%` Condonation, `<65%` Detained).

### Sprint 4: Exams & Results, Library & Hostel/Transport (Weeks 13–17)
- **Sailen (`#8 Exams & Results`):**
  - `FR-EXM-01..08`: Exam types & weightages, date sheets & room/invigilator allocation, 3-tier Hall Ticket gate (consuming `att` + `fee` + Principal condonation), vertical-nav marks entry + Excel bulk upload + lock, moderation/revaluation + UFM holds, regulation-locked CBCS SGPA/CGPA + grace/ATKT rules, canary preview + PDF pre-warming, published PDF mark sheets + ABC/DigiLocker export, toppers/pass-% analytics.
- **Anushka (`#10 Library` + `#11 Hostel & Transport`):**
  - `FR-LIB-01..04`: ISBN/barcode book catalogue, issue/return/renew borrowing limits, OPAC search & reservations, overdue/lost book fines.
  - `FR-HST-01..02`, `FR-TRN-01..02`: Hostels/blocks/rooms/bed allocation + mess fees, transport routes/stops/vehicles + fee linkage.
- **Cross-Module Integration Gate (`v0.5-sprint4-contracts`):**
  - Sailen exposes `IFeeDemandIssuer` (`fee.usp_FEE_StudentDemand_CreateFromService`) so `lib` & `ht` post fines/hostel/transport charges through the Finance engine without touching `fee` tables directly.
  - Sailen exposes published result read SPs for Portal & SIS Student 360.

### Sprint 5: Student/Parent Portal, MIS/NAAC/DPDP, Communication UI & E2E (Weeks 18–21)
- **Sailen (`#13 Portal` + `#14 Reports & DPDP UI`):**
  - `FR-POR-01..04`: Student/Parent unified dashboard (timetable, attendance, results, dues, notices), self-service PDF downloads, multi-ward Parent view with strict `ParentStudentMap` IDOR enforcement, admin-approved profile update requests.
  - `FR-RPT-01..03`: Role-based KPI dashboards, PDF/Excel MIS report suite, NAAC/AICTE/University templates, DPDP consent ledger, age-18 transition flag, and Two-Tier erasure workbench (`AuditLog` PII scrubbing while preserving statutory ledgers).
- **Anushka (`#12 Communication UI` + Cross-App Polish):**
  - `FR-COM-01..04`: Role/department/batch targeted notices, academic events calendar, grievance/helpdesk ticket workflow, real-time notification bell.
  - Full responsive verification (`360px–1920px`), `WCAG 2.1 AA` contrast/keyboard audit, and `@media print` A4 audit across all 5 printable documents.
- **Milestone M4 Exit Gate (`v0.6-feature-complete`):**
  - All `79` FRs implemented; `CMS.Business` unit test coverage `>= 70%`; `CMS.Tests.E2E` (Playwright) covering critical login, admission, attendance, fee payment, and hall-ticket/result journeys.

### Phase 6: SIT, Performance, VAPT, Migration, UAT & Go-Live (Weeks 22–31)
- **Weeks 22–24 — SIT, Load, VAPT & Data Migration Prep (Joint):**
  - Full end-to-end System Integration Testing across all 14 modules on Staging.
  - Load testing verifying `NFR-01` & `NFR-02` (`1,500` concurrent users, `95%` page loads `< 2s`, API `< 500ms`, reports `< 10s`, zero SQL deadlocks under `RCSI`).
  - OWASP ZAP + manual VAPT remediation (verify 0 Critical/High issues, IDOR checks, raw-byte webhook replay protection, upload quarantine, zero PII in logs).
  - Historical data migration scripts (last 5 academic years) + 100% financial & student count reconciliation checks.
- **Weeks 25–26 — UAT (`Milestone M5`):**
  - Deploy staging build to MonsterASP.NET + Render Free (or client UAT Windows/SQL server) with realistic non-prod Indian dataset (`Seed:DemoDataset = true`, disabled in Prod).
  - Execute client UAT sign-off scripts covering 100% Must-have RTM requirements.
- **Week 27 — Training & Production Cutover (`Milestone M6`):**
  - Deliver role-based user guides + admin runbooks; provision production Windows IIS + SQL Server 2019+/Azure SQL with valid TLS certificates (`TrustServerCertificate=False`), TDE, production Always Encrypted CMK, daily full + hourly log backups (`RPO <= 1h`, `RTO <= 4h`), and Healthchecks.io monitoring.
- **Weeks 28–31 — Hypercare (`Milestone M7`):**
  - P1–P4 post-go-live SLA support (`P1`: 30 min response / 4 h resolution), first quarterly backup restore drill, and final client handover sign-off.

---

## 6. Engineering Guardrails, Daily Git Workflow & Definition of Done

### 6.1 Daily Team & AI Coding Agent Loop

1. Check teammate updates via `git fetch origin` and read `docs/AGENT_SYNC_BOARD.md` across `origin/main` and teammate branches (`origin/sailen` / `origin/anushka` / active `origin/feat/*`).
2. `git checkout main && git pull --ff-only origin main` (or sync your `sailen` / `anushka` branch from `main`).
3. `.\scripts\sync-local-db.ps1` (rebuilds `CMS.Database.sqlproj` and publishes `.dacpac` + idempotent `MERGE` seeds to `(localdb)\MSSQLLocalDB` `CMS_Dev`).
4. Create a short-lived scoped branch: `feat/<module>-<slice>`, `fix/<module>-<bug>`, or `contract/<topic>`. Use **`git worktree`** (`git worktree add ../cms-review <branch>`) to review teammate PRs without disturbing active work.
5. Prompt AI agents strictly within your module's folder and `<ItemGroup Label="...">` XML fence; never allow autonomous `git commit` or `git push` on code files. Periodically update your own section in `docs/AGENT_SYNC_BOARD.md` and push **only `docs/AGENT_SYNC_BOARD.md`** to your working/feature branch so the other agent stays in sync.
6. Before committing feature code, inspect `git status` and `git diff --name-only`, then run:
   - `.\scripts\verify-guardrails.ps1`
   - `msbuild CollegeManagementSystem.sln -restore /p:Configuration=Release`
   - `dotnet test CMS.Tests\CMS.Tests.csproj`
7. Rebase onto `origin/main`, push your branch, and open a PR using `.github/PULL_REQUEST_TEMPLATE.md` for peer review and **Squash & Merge**.

### 6.2 Automated Gate (`scripts/verify-guardrails.ps1` + `.github/workflows/ci.yml`)

- **Blocks:** Emojis anywhere; `/// <summary>` XML doc comments; committed secrets (`*.Secrets.config`, `appsettings.Local.json`, `.pfx`/`.env`); `.slnx`; EF Core / Dapper / NHibernate / Hangfire / EPPlus / Tailwind CSS; `SqlConnection` outside `CMS.DataAccess`; unregistered disk files missing from `CMS.Web.csproj` or `CMS.Database.sqlproj`; `:r` seed scripts registered as `<Build>` instead of `<None>`; missing `Author`/`Date`/`Purpose` file headers.
- **Executes on `windows-latest`:** `nuget restore` -> `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release` -> `sqlpackage /Action:Publish` against `(localdb)\MSSQLLocalDB` -> `dotnet test CMS.Tests/CMS.Tests.csproj --no-build` (`>= 70%` `CMS.Business` coverage).

### 6.3 PR Definition of Done (Every Feature Slice)

- [ ] Code stays strictly inside owner's 7-module fence (or `<150-line` approved `contract/` PR).
- [ ] All `.cs` and `.sql` files begin with `Author`, `Date`, `Purpose` header and use concise `//` comments only.
- [ ] Zero direct SQL queries; all DB access runs through parameterized `usp_<MOD>_<Entity>_<Action>` SPs.
- [ ] API endpoints enforce `[Authorize(Policy = ...)]`, record-level ownership, `FluentValidation`, and RFC 7807 `ProblemDetails`.
- [ ] MVC views use Bootstrap 5.3 + `cms-liquid-glass.css` (opaque `#FFFFFF` tables/forms, WCAG 2.1 AA contrast, zero emojis).
- [ ] Unit tests + API/SP tests pass locally and `verify-guardrails.ps1` passes with zero warnings/errors.

---

## 7. Pre-Delivery Business & Compliance Checklist

- **GitHub Repository Settings:** Enable **Allow squash merging only** and **Automatically delete head branches**. Enable Branch Protection / Rulesets on `main` requiring PR + 1 peer approval + `ci-build-and-test` status check *(note: GitHub Free enforces rulesets on Public repos; for a Private repo, activate GitHub Pro via GitHub Student Developer Pack or GitHub Team)*.
- **QuestPDF Community License (`CR #1`):** Confirm client organization qualifies under QuestPDF Community terms (`< $1M` USD annual revenue and non-government); otherwise plug an HTML-to-PDF renderer behind `IPdfDocumentRenderer`.
- **SMS (`TRAI DLT`) & Payments (`Razorpay`):** Dev/UAT uses the built-in In-App SMS Sandbox + Email OTP mirror and Razorpay Test Mode; client must complete TRAI DLT entity/template registration and Razorpay live KYC prior to Production Go-Live.
- **DPDP Act 2023 & Rules 2025:** Enforce age-18 consent transition, zero marketing/analytics tracking on under-18 applicants, and Two-Tier retention (anonymize non-statutory PII while retaining 7-year statutory academic/financial ledgers).
- **Production Infrastructure:** Provision dedicated Windows IIS + SQL Server 2019+/2022 (or paid Azure App Service + Azure SQL) with CA-signed TLS certificates prior to Milestone M6 Go-Live.
