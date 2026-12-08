# College Management System - PRD Match Check, Gap Analysis & E2E QA Report

**Audit Date:** 2026-12-08  
**Baseline Documents:** `CMS-PRD-BRD-001` v1.0 (21-page PRD/BRD), [PRD_BASELINE_CMS-PRD-BRD-001.md](PRD_BASELINE_CMS-PRD-BRD-001.md), [IMPLEMENTATION_PLAN.md](IMPLEMENTATION_PLAN.md) v2.0 (including approved CRs #1–#4 and Decision D-01)  
**Audited Commit:** `820418d` (`sailen` / `origin/main`)  
**Audited Surface:** All 8 projects (`CMS.Database`, `CMS.Models`, `CMS.DataAccess`, `CMS.Business`, `CMS.Api`, `CMS.Web`, `CMS.Worker`, `CMS.Tests`) + Live E2E Browser Testing (`https://localhost:44380`, `https://localhost:7145`)

---

## 1. Executive Verdict & Critique First

The College Management System is **architecturally cohesive, builds cleanly in Release across all 8 projects, passes all repository guardrails, and functions reliably across all 14 modules during live browser walkthroughs** (all 14 prior defects `QA-01..QA-14` verified resolved).

However, when strictly audited against the baseline **79 Functional Requirements**, **12 NFRs**, **11 RBAC Roles**, **Data Access Standards (Sec 9.5)**, **API Conventions (Sec 11.1)**, **Security Controls (Sec 12)**, and **Integrations (Sec 14)**, the system is **feature-complete only at a UAT/demo baseline**, not yet 100% production-ready against `CMS-PRD-BRD-001` v1.0.

Key systemic findings:
1. **Test Suite & Coverage Gate Gaps:** `CMS.Tests` achieves **200/203 passing** on a developer machine with `appsettings.Local.json` (3 endpoint tests fail due to JWT signing key mismatch between `WebApplicationFactory` and hardcoded test fallback keys), and measured `CMS.Business` line coverage is **61.08%** (below the **>= 70%** NFR-09 target, with CI omitting a coverage check).
2. **MVC UI Parity Deficit Behind Working APIs/SPs:** Multiple modules expose read-only tables in `CMS.Web` while write/edit/workflow SPs and API endpoints already exist (e.g., `MasterData` tabs 2–6 and Semesters/GradingSchemes, `Exams` date sheet/marks entry/bulk upload/moderation/types, `Fees` fee structures/concession apply/refunds, `HostelTransport` hostel/room/route/stop/vehicle setup, `Students` edit form/status lifecycle/certificate history/results in Student 360, `Admissions` shortlist/reject/document viewer/cycle management).
3. **Hardcoded / Simulated Integrations & Constants:**
   - Online fee payment (`Portal/Controllers/HomeController.PayDemandOnline`) and admission fee payment (`Admissions/Controllers/HomeController.PayApplicationFee`) generate synthetic `"RZP-*"` strings without Razorpay Order/Checkout integration; `FeeService.ProcessVerifiedWebhookAsync` falls back to hardcoded `"CMS_Dev_Webhook_Hmac_Secret"` even in Production; PayU/CCAvenue and University/ABC/DigiLocker portal exports are absent.
   - PDF generators (`StudentService.cs` L223, `ExamService.cs` L206/480, `FeeService.cs` L202, `MisAndDpdpService.cs` L86) hardcode `"Vivekananda Institute of Technology and Management"` instead of reading `mst.InstitutionProfile` (`"Vidyasagar Institute of Technology and Management"`).
   - `ExamService.ProcessCycleResultsAsync` hardcodes `Cgpa = sgpa;` without aggregating prior semesters, and omits subject-wise performance analytics (`FR-EXM-08`).
4. **RBAC, IDOR, and NFR Security Hardening Gaps:**
   - 11 domain API controllers apply only class-level `[Authorize]` (relying on imperative service checks that silently no-op if unauthenticated); `AdmissionsController` `[AllowAnonymous]` `documents` and `payment` endpoints accept numeric `applicationId` without ownership proof; `01_Auth_Seed.sql` seeds 7 of 11 roles (missing demo users for `HOD`, `LIBRARIAN`, `WARDEN`, `PARENT`, leaving `sis.ParentStudentMap` empty).
   - Cross-cutting NFR controls missing: API rate limiting, response caching, `HSTS`, `Content-Security-Policy`, `HtmlSanitizer`, TDE/Always Encrypted, CORS restricted to MVC origin, Serilog SQL sink wiring (`SqlAppLogWriter` is unattached to Serilog), `Web.Release.config` SSL cookie transforms, and `.resx` localization files.

---

## 2. Build, Database, Guardrails & Automated Test Verification

| Check | Command / Scope | Observed Result | Notes / Gaps |
| :--- | :--- | :--- | :--- |
| **Guardrails** | `scripts/verify-guardrails.ps1` | **PASS** (0 violations across 876 files) | Enforces zero emojis, file headers, SP-only boundary, `.csproj`/`.sqlproj` registration |
| **Database Sync** | `scripts/sync-local-db.ps1 -ProvisionDevLogins` | **PASS** (after archiving orphaned LocalDB `.mdf`/`.ldf`) | Published `CMS.Database.dacpac` + all 14 seed scripts to `(localdb)\MSSQLLocalDB` (`CMS_Dev`), provisioned `cms_app` + `cms_log_writer` |
| **Solution Build** | `MSBuild.exe CollegeManagementSystem.sln /m /p:Configuration=Release` | **PASS** (0 errors across all 8 projects) | Includes `.NET 4.8` `CMS.Web` and SSDT `CMS.Database` |
| **Unit & Integration Tests** | `dotnet test CMS.Tests\CMS.Tests.csproj -c Release --no-build` | **200 Passed, 3 Failed, 0 Skipped (203 total)** | All 3 failures (`AuditEndpointsTests` x2, `AuthEndpointsTests` x1) are test-isolation bugs: `CMS.Api/Program.cs` L21 loads `appsettings.Local.json` `Jwt:SigningKey` in `Testing` env while tests sign JWTs with `JwtOptions.NonProdFallbackSigningKey` |
| **Code Coverage (`NFR-09`)** | `dotnet test --collect:"XPlat Code Coverage"` (Coverlet) | **CMS.Business: 61.08% line / 46.81% branch** | **BELOW >= 70% NFR-09 target** (`CMS.Api` 49.76%, `CMS.DataAccess` 55.88%, `CMS.Models` 70.54%, `CMS.Worker` 54.65%). CI (`.github/workflows/ci.yml`) does not collect or gate coverage |

---

## 3. Live Website End-to-End QA Verification (`https://localhost:44380` & `https://localhost:7145`)

Tested live against `CMS.Web` (IIS Express) and `CMS.Api` (Kestrel + `CMS_Dev` LocalDB) with **0 console errors**, **0 HTTP >= 400 responses**, and **0 broken visible images**:

### 3.1 Guest / Public & Auth Flows
- **`/` (Desktop `1440x900` & Mobile `390x844`):** HTTP 200; 11 `<img>` tags valid; desktop navbar flyouts (`Admissions`, `Programs`, `Campus Life`, `Portals`) pin open on click (`QA-10` verified) and dismiss on `Escape`; `#campus-spotlight` carousel and `Solid Mode` toggle work; mobile `#cmsPublicMobileMenu` drawer fits cleanly at `width=340px` (`x=35..375`) with `Close`, `Solid Mode`, `Apply Now`, and `Sign In` unclipped (`QA-11` verified).
- **`/Admissions` (Public):** Guest sees `Online Application Form` and `Track Status` (`Scrutiny` hidden); empty/invalid email/mobile blocked by validation; valid submission generated `ADM26-001-0016`; invalid tracking (`ADM99-INVALID` + valid phone format) displayed warning banner (`QA-09` verified); sandbox application fee recorded `Paid` (`Ref: RZP-ADM-20261208065419`).
- **`/Auth/Account/Login`, `ForgotPassword`, `ResetPassword`:** Invalid credentials display alert; `Show`/`Hide` toggles work on Login and ResetPassword (`QA-07` verified).

### 3.2 Student Session (`student.sneha` / `Sneha Mukherjee`)
- **`/Portal` (`1440x900` & `390x844`):** Displays `50.00%` (`Detained`) and `Hall Ticket Withheld (BlockedBoth)` (`QA-01` verified); `Pay Online` on `DEM-TUIT-SEM1-1-1004` (`45,000.00 INR`) succeeded (`Pending Fee Dues` updated to `0.00 INR (All Cleared)`, receipt `REC-FY26-010051` generated; `QA-03` verified); `Receipt PDF` (`44,994 B`) and `Bonafide PDF` downloaded cleanly; `Request Contact / Profile Correction` submitted; mobile `body` width `375px` with topbar controls and `Receipt PDF` button unclipped (`QA-11` verified).
- **`/Auth/Account/ChangePassword`:** All 3 `Show`/`Hide` toggles work (`QA-07` verified); sidebar matches Sneha's authorized student links (`QA-08` verified).
- **`/Library` & `/Communication`:** Librarian write forms hidden from Student (`QA-02` verified); Helpdesk ticket submission succeeded.

### 3.3 Principal / Admin Session (`principal.ananya`) & Backend
- **Sign-In Redirect (`?returnUrl=/Portal`):** Redirected Principal cleanly to `/` Command Center rather than Student `/Portal` (`QA-04` verified).
- **All 14 Modules Exercised:**
  - `/Auth` (4 tabs: 7 users, 11 roles, 5 active sessions, 19 login history rows)
  - `/MasterData` (6 tabs; `cms-departments-template.xlsx` `6,570 B` downloaded)
  - `/Admissions?tab=scrutiny` (all 5 status chips filter live: `All` 16, `Submitted` 4, `Verified` 2, `Shortlisted` 8, `Admitted` 1; category labels on all 5 quota cards; text search works; `QA-05` & `QA-12` verified)
  - `/Students` (4 tabs: 25 directory rows, Student 360, Promotion, Certificates)
  - `/Faculty` (6 tabs: 12 profiles, 5 allocations, 27 leave rows, 12 workload, 12 payroll, 2 feedback; live filter & `Print A4 Summary` button present)
  - `/Timetable` (5 tabs + `/Timetable/Home/Print` HTTP 200; mobile `390x844` `body` `375px` with scrollable matrix)
  - `/Attendance` (4 tabs; Load Roster returned 5 students; live `Save` POST succeeded: `"Saved 5 markings (Session #5, 2 shortage alert(s) queued)."`)
  - `/Exams` (Cycle selector + 4 tabs: 1 date sheet, 3 hall tickets, 10 marks, 1 result)
  - `/Fees` (3 tabs: 50 demands, 10 payments, 0 concessions; `Tally XML` served `application/xml`)
  - `/HostelTransport` (3 tabs: 4 hostel rows, 0 charges, 1 transport route; mobile `390x844` `body` `375px`)
  - `/Communication` (7 tabs; all 5 `+` collapse forms expand cleanly with 0 final overlap; minor mid-transition CSS collapse overlap still briefly visible during animation; mobile `390x844` `body` `375px`)
  - `/Reports` (`Action` defaults to `""`, initial load shows 25/48 audit entries, filter & Reset work; `QA-06` verified)
  - `/Reports/Mis` (KPIs: 25 students, 12 faculty, `407,500.00 INR` collected, non-zero conversion/program bars, live NAAC filter `4 -> 2` rows, DPDP consent ledger; `QA-14` verified)
- **Backend Health & Swagger:** `https://localhost:7145/health/ready` (`200 Healthy`), `https://localhost:7145/swagger/index.html` (`200 OAS 3.0`).

---

## 4. Prioritized Gap Register (Missing / Partial / Stubbed vs PRD `CMS-PRD-BRD-001`)

### Priority 0 — Security, Data Integrity & Correctness Blockers
1. **Missing API Endpoint `[Authorize(Policy = ...)]` + Permissive Unauthenticated Service Fallback:**
   - 11 controllers (`AdmissionsController`, `StudentsController`, `AttendanceController`, `ExamsController`, `FeesController`, `LibraryController`, `HostelTransportController`, `NoticesController`, `NotificationsController`, `PortalController`, `MisAndDpdpController`) use bare class-level `[Authorize]`; `MasterDataController` leaves GET/export open at class-level `[Authorize]`.
   - Service guards (`AdmissionsService`, `ExamService`, `FeeService`, `AttendanceService`, `MisAndDpdpService`) return silently if `_currentUser == null || !_currentUser.IsAuthenticated`, and `PortalService.ResolvePortalStudentIdAsync` (L180-183) defaults to student `1001`.
   - `AttendanceService.EnforceStudentOrWardScope` does not block `ACCOUNTANT`/`LIBRARIAN`/`WARDEN` from reading student percentages/eligibility/condonations; `FacultyController.ListDirectory` and `ListAllocations` allow `STUDENT`/`PARENT` reads.
2. **Unauthenticated Admissions IDOR (`AdmissionsController` L65-81):**
   - `[AllowAnonymous] POST applications/{applicationId}/documents` and `POST applications/{applicationId}/payment` accept raw sequential `applicationId` without `applicationNo`+`mobile` verification, allowing any caller to upload documents or mark any application `Paid`.
3. **Production Razorpay Webhook Fallback Secret (`FeeService.cs` L171):**
   - Empty `Fees:WebhookSecret` falls back to `"CMS_Dev_Webhook_Hmac_Secret"` unconditionally instead of failing fast in Production.
4. **Hardcoded CGPA (`ExamService.cs` L406) & Exam Marks/Moderation/Cycle Gaps (`FR-EXM-01..08`):**
   - `ProcessCycleResultsAsync` sets `Cgpa = sgpa;` without aggregating prior semesters, normalizes partial exam weightages if some exam components are missing, ignores `ExamTypes.PassingPercent` / `Regulations.PassMinTotalPercent`, and processes unlocked marks.
   - `RenderHallTicketPdfAsync` re-checks attendance live but does **not** re-check live fee dues (`_feeDuesGateway`), and defaults missing attendance rows to `100.00% Eligible`.
   - `ExamsController` lacks `POST /types` and `POST /cycles`; `ExamService` does not enforce faculty-course ownership (`fac.SubjectAllocations`) on marks entry/upload/lock.
5. **Decoupled Attendance Roster & Cross-Semester Timetable Clash Blind Spot (`FR-TT-02/04`, `FR-ATT-01/04`):**
   - `att.usp_ATT_Roster_ListBySection` queries static `att.StudentRosters` (7 seeded rows) which is never synced by `sis.usp_SIS_Student_CreateFromAdmission` or `usp_SIS_Student_Upsert` (25+ SIS students).
   - `usp_TT_TimetableEntry_Upsert`, `usp_TT_TimetableEntry_SetStatus`, `usp_TT_Substitute_Assign`, `usp_TT_AvailableSubstitutes_List`, and `TimetableService` filter faculty/room clash checks by `SemesterNumber`, permitting double-booking across concurrent semesters.
   - `AttendanceService.CapturePeriodAttendanceAsync` blocks substitute faculty assigned in `tt.TimetableSubstitutes`; `DispatchShortageAlertsAsync` sends either SMS *or* Email (never both), records cooldown before `EnqueueAsync`, and reads contacts from `att.StudentRosters`.
6. **Auth RBAC & Enforcement Drift (`FR-AUTH-03/04/08`):**
   - `AuthModuleExtensions.RequireUserManager` grants `PRINCIPAL` user-management write access, contradicting `01_Auth_Seed.sql` (view-only) and PRD Sec 3.
   - `MustChangePassword` is only a soft login redirect (no global MVC filter or API guard blocks navigation away from `ChangePassword`).
   - `CMS.Api/Program.cs` (`AddJwtBearer`) does not check `auth.UserSessions.IsRevoked`, so logged-out/revoked tokens stay valid until expiry (20 min).
   - `Web.Release.config` does not transform `SessionCookieSecure="false"` and `<httpCookies requireSSL="false" />` to `true`.

### Priority 1 — Major Functional, MVC UI & Integration Gaps
7. **Missing MVC UI Controls Over Existing Backend APIs/SPs:**
   - **Master Data (`FR-MST-01..05`):** Tabs 2–6 (`Departments`, `Programs`, `Courses`, `Sections`, `Regulations`, `FeeHeads`, `Holidays`, `InstitutionProfile`) are read-only tables; CR #2 state-transition buttons are missing on `years` tab; `Semesters` and `GradingSchemeEntries` have no UI or BFF actions; `LastImportResult` validation report is never rendered in `MasterData/Views/Home/Index.cshtml`.
   - **Admissions (`FR-ADM-01/04/05`):** Application form omits `Gender`, `IsPwD`, `GuardianName`, `GuardianMobile`, `AddressLine`, `State`; no Cycle CRUD/quota UI; Scrutiny lacks `Shortlist`, `Reject` (with remarks), `Withdraw`, `ApplicationStageLogs` timeline, uploaded document preview/download, and Merit List table/export.
   - **SIS (`FR-STU-01..06`):** Missing Create/Edit Student form, Status Lifecycle UI (`Detained`/`Transferred`/`Dropped`/`PassedOut`), multi-dropdown search filters (`Program`/`Batch`/`Section`/`Status`), Student Photo & `StudentDocuments` & Academic History schema/storage, Exam Results in Student 360, Certificate history table, and Registrar approval queue UI for `ProfileUpdateRequests`.
   - **Faculty (`FR-FAC-01/03/04/06`):** Profile edit action & `EmploymentStatus` selector missing; `Cancel` / `HodApproved` / remarks / Leave Balance / Leave Type management missing; `WorkloadStatus == "Underutilized"` vs `"Underloaded"` mismatch (`Faculty/Views/Home/Index.cshtml` L775); `STUDENT` lacks `FAC.VIEW` permission so Student Feedback (`FR-FAC-06`) is unreachable in Portal/Faculty UI, and `FeedbackComments` is never rendered.
   - **Timetable (`FR-TT-01/02/04`):** `periods`/`rooms`/`schedule` tabs lack Edit actions; Day 7 (Sunday) hardcoded out of grid; `substitutes` dropdown lists all faculty instead of calling `/substitutes/available`.
   - **Attendance (`FR-ATT-01/02/05`):** `DailyAbsentees` table missing from UI; `MonthlyRegister` table/filters missing from UI; existing session roll-call does not load saved markings (`GetSessionDetailAsync`) when re-selected; no Condonation submission UI.
   - **Exams (`FR-EXM-01/02/04/05/07/08`):** Exam Types/Cycles, Date Sheet form, Marks Entry, Bulk Excel Upload, Marks Lock, Moderation/Re-evaluation UI & `GET` history, and Subject-wise Analytics (`FR-EXM-08`) are absent from MVC UI (and Subject-wise Analytics is absent from DB/API).
   - **Fees (`FR-FEE-01/03/06/07/08`):** MVC UI lacks Fee Structure create/edit, Concession request creation, Refunds & cancellations (`FR-FEE-07` — also missing from `FeesController` API), Late Fee / fine rules & automated due reminders (`FR-FEE-06`), and Daily Collection / Head-wise fee reports (`FR-FEE-08`).
   - **Hostel & Transport (`FR-HST-01/02`, `FR-TRN-01/02`):** MVC UI lacks forms to create/edit Hostels, Rooms, Routes, Stops, Vehicles; `GenerateHostelChargesAsync` (`HostelTransportService.cs` L101-117) does not mark `FeeSyncStatus = "Synced"` after creating `fee` demands (risking duplicate demands); `LibraryService` and `HostelTransportService` hardcode `AcademicYearId = 1` / `SemesterNumber = 1`.
   - **Portal & Demo Seeds (`FR-POR-01..04`, Sec 5.2):** `01_Auth_Seed.sql` has zero seeded users for `HOD`, `LIBRARIAN`, `WARDEN`, `PARENT` (`sis.ParentStudentMap` empty); `usp_AUTH_User_GetByLogin.sql`, `usp_AUTH_User_GetById.sql`, and `SqlAuthRepository.MapUserCredentialRecord` NEVER query `sis.ParentStudentMap` to populate `WardStudentIds` (so `cms_ward_id` JWT claims are never issued and a logged-in `PARENT` gets HTTP 403 in `FeeService`, `ExamService`, `LibraryService`, and `HostelTransportService`); Portal shows only `PublishedResults[0]` and overall attendance % (omits subject-wise % and history), queries notices without `matchTargetsOnly: true`, uses `DateTime.UtcNow.DayOfWeek` instead of IST; Staff visiting `/Portal` see Student `1001`.
   - **Fees, Library & Communication Details (`FR-FEE-02/03/05/08`, `FR-LIB-01..04`, `FR-COM-01/03`):** `usp_FEE_Demand_GenerateForTerm.sql` ignores `InstallmentsAllowed`; `usp_FEE_Concession_Review.sql` marks fully waived demands `'Paid'` instead of `'Waived'`; `usp_FEE_Payment_Record.sql` hardcodes `REC-FY26-` and marks `DD` as `Cleared`; `FeeService.ExportOutstandingExcelAsync` passes `demandStatus: null` (including `Paid` rows); `Library` has no Journal fields, no Copy/Member/Policy/Waive UI, no reservation expiry job, and one-way-only `LIB-FINE` sync; `usp_COM_Notice_GetTargetRecipients.sql` ignores `ProgramId`/`BatchLabel`; `Communication/HomeController.cs` L460 parses `datetime-local` as UTC.
   - **Reports (`FR-RPT-01..03`):** Role-specific dashboards for Faculty/HOD/Accountant/ExamController are absent; AICTE and University/ABC/DigiLocker portal exports (`Sec 14`) are missing.
8. **Real Payment Gateway & SMS Vendor Integrations (`FR-ADM-03`, `FR-FEE-04`, Sec 14):**
   - Portal and Admissions simulate `"RZP-*"` IDs client-side without Razorpay Order API / Checkout modal; PayU/CCAvenue are absent; SMS uses Dev Sandbox (`comm.SmsSandboxMessages`) without a DLT HTTP vendor adapter.
   - Several services (`AuthService`, `AdmissionsService`, `FacultyService`, `TimetableService`, `ExamService`) enqueue raw JSON via `INotificationDispatcher` instead of `ITemplatedNotificationService`, resulting in raw JSON email payloads or plaintext OTPs persisted in `comm.OutboxJobs.PayloadJson`.
9. **Wrong Hardcoded Institution Name in PDFs:**
   - `StudentService.cs` L223, `ExamService.cs` L206/480, `FeeService.cs` L202, and `MisAndDpdpService.cs` L86 hardcode `"Vivekananda Institute of Technology and Management"` instead of reading `mst.InstitutionProfile` (`"Vidyasagar Institute of Technology and Management"`).

### Priority 2 — Cross-Cutting NFR, API Contract & DB Standard Deviations
10. **NFR & Security Controls Missing vs PRD Sec 8 & 12:**
    - No `IMemoryCache`/response caching (`NFR-01/02`), no API rate limiting (`Sec 11.1`), no CORS policy restricted to MVC origin (`Sec 11.1`), no `HSTS`, no `Content-Security-Policy` (views use inline `<script>` / `onchange=` / `onclick=` and unpinned CDN links), no `HtmlSanitizer`, no TDE or Always Encrypted (`Students.sql` stores `MaskedAadhaar`/`AadhaarHashHex` only; email/mobile/DOB/address remain plaintext), no `.resx` localization resource files (`NFR-12`).
    - Serilog SQL sink (`CR #3`): `CMS.Api.csproj` does not reference `Serilog.Sinks.MSSqlServer` and `Program.cs` does not wire `ISqlAppLogWriter` into Serilog (`WriteTo: Console` only).
    - DPDP Erasure (`usp_DPDP_Erasure_Process`) scrubs `sis.Students` and `EntityName='sis.Students'` audit logs, leaving denormalized PII in `adm.Applications`, `fee.StudentFeeDemands`, `exam.*`, `lib.LibraryMembers`, `ht.*`, `att.*`, `auth.Users`, and `comm.OutboxJobs`; no age-18 consent transition trigger.
11. **API Envelope & Paging Deviations (`Sec 11.1`):**
    - `ApiEnvelope<T>` uses `{ success, data, error, correlationId, timestampUtc }` instead of `{ success, message, data, errors[], traceId }`.
    - `PagedRequest` uses `pageNumber`/`sortDescending` instead of `pageNo`/`sortDir`; most domain list endpoints are unpaged (`OFFSET/FETCH` only on `Users`, `LoginHistory`, `AuditLog`); SQL ignores `SortBy`/`SortDescending`.
    - Payment idempotency key is implemented only on `/fees/webhook/razorpay`, not on `POST /fees/payments` or `POST /admissions/applications/{id}/payment`.
12. **Database Stored Procedure & Column Deviations (`Sec 9.5`):**
    - Inspected SPs rely on `SET XACT_ABORT ON` rather than `TRY...CATCH` + `THROW`.
    - `CMS.Database/exam/StoredProcedures/usp_EXM_Cycle_List.sql` defines `[exam].[usp_EXM_Cycle_And_Type_List]` (file/procedure name mismatch).
    - Tables use `IsActive` / `CreatedAtUtc` / `UpdatedAtUtc` instead of `IsDeleted`, `CreatedBy`, `CreatedOn`, `ModifiedBy`, `ModifiedOn`.
13. **Test Isolation Bug (`CMS.Tests`):**
    - `CMS.Api/Program.cs` L21 loads `appsettings.Local.json` even when `EnvironmentName == "Testing"`, breaking 3 `WebApplicationFactory` tests (`AuditEndpointsTests` x2, `AuthEndpointsTests` x1) whenever a local dev `Jwt:SigningKey` is configured.

---

## 5. Module-by-Module Functional Requirements Matrix (All 79 FRs)

*Legend: `MATCH` = implemented end-to-end (DB -> API -> MVC UI); `PARTIAL` = backend/API or partial UI exists with documented gaps; `MOCKED/STUBBED` = simulated workflow without real external integration; `MISSING` = absent across layers.*

| Module | Req. IDs | `MATCH` | `PARTIAL` | `MOCKED` | `MISSING` | Key Observed Status & Top Missing Pieces |
| :--- | :--- | :---: | :---: | :---: | :---: | :--- |
| **7.1 Auth & Users** | `FR-AUTH-01..08` | 2 (`01,02`) | 6 (`03..08`) | 0 | 0 | `PRINCIPAL` over-permissioned in `RequireUserManager`; soft-only `MustChangePassword`; no JWT revocation check; no self-service session/history UI for non-admins; 2FA sends email JSON vs SMS template. |
| **7.2 Master Data** | `FR-MST-01..05` | 0 | 5 (`01..05`) | 0 | 0 | Backend/API/SPs + CR #2 states exist; MVC tabs 2-6 read-only; Semesters & GradingSchemes absent from MVC; logo upload missing; `LastImportResult` validation report not rendered in UI. |
| **7.3 Admissions** | `FR-ADM-01..08` | 0 | 7 (`01,02,04..08`) | 1 (`03`) | 0 | Application fee is synthetic `"RZP-ADM-*"` stub; `[AllowAnonymous]` IDOR on docs/payment; MVC drops guardian/gender/address; no Shortlist/Reject/Doc-viewer/Merit-table/Cycle UI; merit weights hardcoded `0.60/0.40`. |
| **7.4 SIS** | `FR-STU-01..06` | 0 | 6 (`01..06`) | 0 | 0 | No Student Photo/Documents/Academic History schema; MVC lacks Edit form, Status Lifecycle UI, dropdown filters, Results in Student 360, Certificate history; wrong institution name in PDFs. |
| **7.5 Faculty & Staff** | `FR-FAC-01..06` | 1 (`02`) | 5 (`01,03..06`) | 0 | 0 | Missing profile Edit & status dropdown; missing Cancel/HOD-recommend/Balance/Type UI; `Underutilized` vs `Underloaded` dot bug; payroll ignores biometric; Student feedback hidden (`FAC.VIEW` missing) & comments not rendered. |
| **7.6 Timetable** | `FR-TT-01..04` | 1 (`03`) | 3 (`01,02,04`) | 0 | 0 | Cross-semester clash blind spot (`SemesterNumber` filter in SPs/service); `periods`/`rooms`/`schedule` lack Edit UI; `/substitutes/available` not wired in UI; attendance blocks substitutes. |
| **7.7 Attendance** | `FR-ATT-01..06` | 0 | 6 (`01..06`) | 0 | 0 | `att.StudentRosters` (7 rows) decoupled from `sis.Students` (25 rows); re-loading session doesn't fetch saved marks; Daily Absentees & Monthly Register tables missing in UI; alert sends SMS *or* Email; `AttendanceController` lacks endpoint policies. |
| **7.8 Exams & Results** | `FR-EXM-01..08` | 0 | 8 (`01..08`) | 0 | 0 | `Cgpa = sgpa` hardcoded; MVC lacks UI for Types/Cycles (`POST /types`, `POST /cycles` also missing in API), Date Sheet form, Marks Entry, Excel Upload, Lock, Moderation; Hall Ticket PDF skips live fee re-check; subject-wise analytics missing. |
| **7.9 Fees & Finance** | `FR-FEE-01..08` | 0 | 7 (`01..05,07,08`) | 0 | 1 (`06` partial/missing rules) | Structure CRUD, Concession creation, Refunds (`FR-FEE-07` missing in API & UI), Late fee/fine automation (`FR-FEE-06`), Daily/Head-wise reports (`FR-FEE-08`) missing in UI/API; webhook secret has hardcoded fallback; Portal simulates `"RZP-*"`. |
| **7.10 Library** | `FR-LIB-01..04` | 2 (`01,04`) | 2 (`02,03`) | 0 | 0 | Strongest Anushka module (OPAC, circulation, reservations, fines -> `IFeeDemandIssuer`, `CanManageLibrary` UI guard); minor gaps: hardcoded `AcademicYearId=1, SemesterNumber=1` on fines, class-level `[Authorize]` on API. |
| **7.11 Hostel & Transport** | `FR-HST-01..02`, `FR-TRN-01..02` | 0 | 4 | 0 | 0 | Allocation/vacate/charges/passes work; MVC UI lacks Hostel/Room/Route/Stop/Vehicle create/edit forms; `GenerateHostelChargesAsync` doesn't update `FeeSyncStatus='Synced'` (duplicate demand risk); hardcoded `SemesterNumber=1`. |
| **7.12 Communication** | `FR-COM-01..04` | 2 (`01,03`) | 2 (`02,04`) | 0 | 0 | Notices, Events, Helpdesk, Bell, Outbox, `CMS.Worker`, SMS Sandbox work end-to-end; SMS uses Sandbox (no DLT HTTP vendor); some modules bypass `ITemplatedNotificationService` and enqueue raw JSON. |
| **7.13 Student/Parent Portal** | `FR-POR-01..04` | 0 | 4 (`01..04`) | 0 | 0 | Unified dashboard, PDFs, online pay, profile request work; `01_Auth_Seed.sql` seeds 0 `PARENT` users (`ParentStudentMap` empty); Portal shows only `PublishedResults[0]` & overall attendance %; no Registrar review UI for profile requests. |
| **7.14 Reports & Audit** | `FR-RPT-01..04` | 1 (`04`) | 3 (`01..03`) | 0 | 0 | Audit Log Viewer + MIS/NAAC/DPDP work; missing role dashboards for Faculty/HOD/Accountant/ExamController; missing AICTE/University exports; DPDP erasure omits denormalized PII tables; wrong institution name in NAAC PDF. |
| **Total (79 FRs)** | **FR-01..79** | **9** | **69** | **1** | **0–1** | Core architecture & E2E happy paths are operational, with documented UI parity, security hardening, and calculation/integration gaps. |
