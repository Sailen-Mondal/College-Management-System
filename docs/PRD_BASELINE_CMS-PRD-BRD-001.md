# Baseline PRD / BRD Reference (`CMS-PRD-BRD-001`, Version 1.0)

**Document ID:** `CMS-PRD-BRD-001`
**Version:** `1.0 (Baseline for Sign-off)`
**Date:** `01 December 2026`
**Prepared by:** Project Manager, PMO
**Status:** Draft for Stakeholder Review

---

## 1. Business Objectives & Success Metrics (`BO-01` to `BO-08`)

| ID | Business Objective | KPI / Success Metric | Target |
| :--- | :--- | :--- | :--- |
| `BO-01` | Reduce administrative effort | Manual data-entry hours per month | `-60%` within 6 months of go-live |
| `BO-02` | Faster examination results | Days from last exam to result publication | `<= 7 days` |
| `BO-03` | Improve fee collection | On-time fee collection rate | `>= 95%`; online share `>= 70%` |
| `BO-04` | Improve attendance compliance | Students below `75%` identified in real time | `100%` daily alerting |
| `BO-05` | Single source of truth | Duplicate student records | `0` duplicates (unique enrolment no.) |
| `BO-06` | Regulatory readiness | Time to compile NAAC / University reports | `< 1 day` (system-generated) |
| `BO-07` | Stakeholder satisfaction | User satisfaction survey (students, parents, staff) | `>= 4.0 / 5` |
| `BO-08` | System adoption | Active monthly users vs. provisioned | `>= 85%` by month 3 |

---

## 2. Project Scope (Release 1.0 vs Out of Scope)

- **In Scope (Release 1.0):** Auth/RBAC; Master data; Admissions; Student Information System (SIS); Faculty & staff; Timetable; Attendance; Examinations & Results; Fees & Finance; Library; Hostel & Transport; Notices/events/notifications; Student & Parent self-service portal; Dashboards & MIS reports (PDF/Excel); Audit trail & admin.
- **Out of Scope (Release 1.0):** Native Android/iOS mobile apps (responsive web only; Release 2.0); Full LMS / online classes / proctored online exams; Full payroll statutory compliance engine (salary export only); Full general-ledger accounting (Tally export instead); Migration of records older than 5 academic years (read-only archive).
- **Future Backlog:** Mobile apps, Moodle LMS integration, AI dropout prediction, placement cell, alumni portal, research/publication tracking, online proctored exams.

---

## 3. Stakeholders & 11 User Roles (RBAC)

| Role | Key Permissions |
| :--- | :--- |
| **Super Admin** | Full system configuration, user & role management, master data, audit logs |
| **Management / Principal** | Read-only dashboards across all modules, approvals (concessions, leave) |
| **Registrar / Admin Staff** | Admissions, student records, certificates, notices |
| **HOD** | Department timetable, subject allocation, attendance & marks approval, dept. reports |
| **Faculty** | Own timetable, mark attendance, enter marks, view class lists, apply leave |
| **Exam Controller** | Exam schedule, hall tickets, moderation, result processing and publishing |
| **Accountant** | Fee structures, invoices, collections, refunds, fee reports |
| **Librarian** | Catalogue, issue/return, fines |
| **Hostel / Transport Warden** | Room/route allocation, related fees |
| **Student** | Profile, timetable, attendance, results, fee payment, library, notices |
| **Parent / Guardian** | Ward's attendance, results, fees, notices (read-only + payment) |

---

## 4. Business Requirements (`BR-01` to `BR-11`)

| ID | Business Requirement | Priority | Objective |
| :--- | :--- | :--- | :--- |
| `BR-01` | The college shall operate admissions online, from application to enrolment. | Must | `BO-01`, `BO-05` |
| `BR-02` | Every student shall have one unique record reused across all modules. | Must | `BO-05` |
| `BR-03` | Attendance shall be captured per subject per period by faculty at source. | Must | `BO-04` |
| `BR-04` | Examination marks, grading and results shall be computed by the system per university rules. | Must | `BO-02` |
| `BR-05` | Students/parents shall be able to pay fees online and receive instant receipts. | Must | `BO-03` |
| `BR-06` | Management shall have real-time dashboards for admissions, attendance, results and finance. | Must | `BO-06` |
| `BR-07` | The system shall generate regulatory reports (NAAC/AICTE/University formats). | Should | `BO-06` |
| `BR-08` | The system shall notify stakeholders automatically via email/SMS. | Should | `BO-04`, `BO-07` |
| `BR-09` | Library, hostel and transport shall be managed and linked to student fees. | Should | `BO-01` |
| `BR-10` | All data changes shall be auditable (who, what, when). | Must | Compliance |
| `BR-11` | The system shall be accessible on desktop and mobile browsers. | Must | `BO-07`, `BO-08` |

---

## 5. All 79 Functional Requirements (MoSCoW: `M` = Must, `S` = Should, `C` = Could)

### 7.1 Authentication, Authorization & User Management
- `FR-AUTH-01` (`M`): Login with username/email and password; passwords hashed (PBKDF2/BCrypt) with salt.
- `FR-AUTH-02` (`M`): JWT access token (15-30 min) + refresh token issued by Core API; MVC stores token in secure `HttpOnly` cookie.
- `FR-AUTH-03` (`M`): Role-based and permission-based authorization on every page and API endpoint.
- `FR-AUTH-04` (`M`): Forgot/reset password via email OTP/link with expiry; force password change on first login.
- `FR-AUTH-05` (`M`): Account lockout after 5 failed attempts; configurable password policy.
- `FR-AUTH-06` (`M`): Admin can create users, assign roles, activate/deactivate, and reset passwords.
- `FR-AUTH-07` (`S`): Two-factor authentication (OTP) for Admin, Accountant and Exam Controller roles.
- `FR-AUTH-08` (`S`): Login history and session management (logout from all devices).

### 7.2 Master Data & Configuration
- `FR-MST-01` (`M`): Manage academic years and semesters/terms; one active academic year at a time *(see approved CR #2 in Implementation Plan for concurrent lifecycle states)*.
- `FR-MST-02` (`M`): Manage departments, programs (UG/PG), courses/subjects (credits, type: theory/lab), sections and batches.
- `FR-MST-03` (`M`): Configure grading schemes, grade points, pass criteria per program/regulation.
- `FR-MST-04` (`M`): Configure fee heads, holidays calendar, institution profile and logo.
- `FR-MST-05` (`S`): Bulk import masters from Excel templates with validation report.

### 7.3 Admissions
- `FR-ADM-01` (`M`): Public online application form with program selection, personal, academic and guardian details.
- `FR-ADM-02` (`M`): Document upload (photo, marksheets, ID, category certificates); type/size validation (`PDF/JPG <= 2 MB`).
- `FR-ADM-03` (`M`): Application fee payment online; application number generated.
- `FR-ADM-04` (`M`): Application scrutiny workflow: `Submitted > Verified > Shortlisted > Admitted / Rejected`.
- `FR-ADM-05` (`M`): Merit list generation by configurable criteria (marks %, entrance score, category quota).
- `FR-ADM-06` (`M`): On admission confirmation, auto-create student record with unique Enrolment/Roll No.
- `FR-ADM-07` (`S`): Applicant status tracking portal and email/SMS notifications at each stage.
- `FR-ADM-08` (`S`): Admission analytics: applications by program, source, category, conversion rate.

### 7.4 Student Information System (SIS)
- `FR-STU-01` (`M`): Maintain student profile: personal, contact, guardian, academic history, documents, photo.
- `FR-STU-02` (`M`): Search/filter students by enrolment no., name, program, batch, section, status.
- `FR-STU-03` (`M`): Semester promotion (bulk) based on results and rules; detain/re-admit handling.
- `FR-STU-04` (`M`): Student status lifecycle: `Active`, `Detained`, `Transferred`, `Dropped`, `Passed-out (Alumni)`.
- `FR-STU-05` (`S`): Generate ID card, bonafide, transfer (TC) and character certificates as PDF.
- `FR-STU-06` (`S`): Student 360 view: attendance, results, fees, library, hostel on one screen.

### 7.5 Faculty & Staff Management
- `FR-FAC-01` (`M`): Maintain employee profiles: personal, qualifications, experience, designation, department.
- `FR-FAC-02` (`M`): Subject allocation to faculty per section/semester by HOD.
- `FR-FAC-03` (`M`): Leave management: apply, approve/reject (HOD/Principal), leave balance.
- `FR-FAC-04` (`S`): Faculty workload report (hours per week).
- `FR-FAC-05` (`S`): Monthly attendance/leave export for the payroll system.
- `FR-FAC-06` (`C`): Student feedback on faculty (anonymous, per subject).

### 7.6 Timetable
- `FR-TT-01` (`M`): Define periods/slots, rooms/labs and working days.
- `FR-TT-02` (`M`): Create class timetable per section with clash detection (faculty, room, section).
- `FR-TT-03` (`M`): View timetable by section, faculty and room; print/export PDF.
- `FR-TT-04` (`S`): Substitute/arrangement assignment when faculty is on leave.

### 7.7 Attendance
- `FR-ATT-01` (`M`): Faculty marks subject-wise attendance per period (`Present/Absent/Leave/OD`) from timetable.
- `FR-ATT-02` (`M`): Edit window configurable (e.g. same day); later edits require HOD approval and are audited.
- `FR-ATT-03` (`M`): Automatic calculation of attendance % per subject and overall.
- `FR-ATT-04` (`M`): Alerts to student/parent when attendance falls below threshold (default `75%`).
- `FR-ATT-05` (`M`): Reports: daily absentees, monthly register, shortage list, condonation list.
- `FR-ATT-06` (`C`): Staff attendance integration with biometric devices (import).

### 7.8 Examinations & Results
- `FR-EXM-01` (`M`): Define exam types (`Internal/CIA`, `Mid-term`, `Practical`, `Semester-end`) and weightage.
- `FR-EXM-02` (`M`): Exam scheduling with date sheet, room and invigilator allocation.
- `FR-EXM-03` (`M`): Hall ticket generation with eligibility checks (attendance, fee dues).
- `FR-EXM-04` (`M`): Marks entry by faculty with max-marks validation; bulk Excel upload; lock after submission.
- `FR-EXM-05` (`S`): Moderation/re-evaluation workflow with audit trail.
- `FR-EXM-06` (`M`): Result processing: totals, grades, SGPA/CGPA, pass/fail, backlog (arrears) tracking.
- `FR-EXM-07` (`M`): Result publishing with approval; student view and PDF grade card / mark sheet.
- `FR-EXM-08` (`S`): Result analytics: pass %, toppers, subject-wise performance.

### 7.9 Fees & Finance
- `FR-FEE-01` (`M`): Define fee structures by program, year, category (tuition, exam, hostel, transport, misc.).
- `FR-FEE-02` (`M`): Generate student fee demands/invoices per term with due dates and installments.
- `FR-FEE-03` (`M`): Concessions, scholarships and waivers with approval workflow.
- `FR-FEE-04` (`M`): Online payment via payment gateway (UPI/cards/net banking) with webhook reconciliation.
- `FR-FEE-05` (`M`): Counter collection (cash/cheque/DD) with auto-numbered PDF receipts.
- `FR-FEE-06` (`M`): Late fee / fine rules; due reminders via email/SMS.
- `FR-FEE-07` (`S`): Refunds and cancellations with approval.
- `FR-FEE-08` (`M`): Reports: daily collection, head-wise, defaulters, outstanding; export to accounting (Tally).

### 7.10 Library
- `FR-LIB-01` (`M`): Catalogue books/journals (ISBN, author, publisher, copies, rack location, barcode).
- `FR-LIB-02` (`M`): Issue/return/renew with borrowing limits by member type; due-date calculation.
- `FR-LIB-03` (`M`): Fines for overdue/lost books, linked to student dues.
- `FR-LIB-04` (`S`): OPAC search for students/faculty; reservation of issued books.

### 7.11 Hostel & Transport
- `FR-HST-01` (`S`): Manage hostels, blocks, rooms, bed capacity; allocate/vacate students.
- `FR-HST-02` (`S`): Hostel fee linkage and mess charges.
- `FR-TRN-01` (`S`): Manage routes, stops, vehicles, drivers; assign students to route/stop.
- `FR-TRN-02` (`S`): Transport fee linkage by route/stop.

### 7.12 Communication & Notices
- `FR-COM-01` (`M`): Publish notices/circulars targeted by role, department, program, batch.
- `FR-COM-02` (`M`): Email and SMS notifications through configurable templates; in-app notification bell.
- `FR-COM-03` (`S`): Academic events calendar.
- `FR-COM-04` (`C`): Grievance/helpdesk tickets with status tracking.

### 7.13 Student & Parent Portal
- `FR-POR-01` (`M`): Dashboard: today's timetable, attendance %, latest results, fee dues, notices.
- `FR-POR-02` (`M`): Download receipts, hall tickets, grade cards, certificates.
- `FR-POR-03` (`M`): Parent login linked to one or more wards.
- `FR-POR-04` (`S`): Profile update requests requiring admin approval.

### 7.14 Reports, Dashboards & Audit
- `FR-RPT-01` (`M`): Role-based dashboards with KPIs and charts (admissions, attendance, results, collections).
- `FR-RPT-02` (`M`): Standard reports with filters; export to PDF and Excel.
- `FR-RPT-03` (`S`): Regulatory report templates (NAAC/AICTE/University).
- `FR-RPT-04` (`M`): Audit log viewer: user, action, entity, old/new value, timestamp, IP address.

---

## 6. Non-Functional Requirements (`NFR-01` to `NFR-12`)

- `NFR-01` Performance: `95%` page loads `< 2 s`, API responses `< 500 ms`, reports `< 10 s`.
- `NFR-02` Scalability: `10,000` students, `1,000` staff, `1,500` concurrent users; horizontal scaling of API.
- `NFR-03` Availability: `99.5%` uptime during academic hours (`7 AM - 10 PM`), planned maintenance announced `48 h` ahead.
- `NFR-04` Security: OWASP Top 10, HTTPS/TLS 1.2+, JWT, anti-forgery tokens, parameterized stored procedures only, encryption at rest (TDE) for PII.
- `NFR-05` Privacy: India DPDP Act 2023 compliance, consent capture, PII masked in logs.
- `NFR-06` Usability: Responsive UI on `360 px` to `1920 px`, max `3` clicks to common tasks, WCAG 2.1 AA.
- `NFR-07` Compatibility: Latest two versions of Chrome, Edge, Firefox, Safari.
- `NFR-08` Reliability / DR: Daily full + hourly log backups; `RPO <= 1 h`, `RTO <= 4 h`; quarterly restore drill.
- `NFR-09` Maintainability: Layered architecture, coding standards, Swagger docs, unit test coverage `>= 70%` for business logic.
- `NFR-10` Auditability: All create/update/delete operations audited; retained `7 years`.
- `NFR-11` Logging & Monitoring: Serilog, correlation IDs, health-check endpoints, error alerting.
- `NFR-12` Localization: `dd-MMM-yyyy` date, `INR` currency defaults, English UI resource-file ready.

---

## 7. Security, Integrations, Milestones & Acceptance Samples

- **Security Controls:** Parameterized Stored Procedures only + least-privilege DB login (`EXECUTE` only); Razor auto-encoding + CSP + `HtmlSanitizer`; `[ValidateAntiForgeryToken]` + `SameSite` cookies; JWT short expiry + refresh rotation + lockout + 2FA; API policy RBAC + record-level checks; TLS 1.2+/HSTS/TDE/Always Encrypted + Key Vault/protected config; Whitelisted file uploads (`<= 2 MB`), virus scan, outside web root with random names; security logs with zero passwords/tokens/PII; VAPT + OWASP ZAP in CI.
- **Integrations:** Razorpay/PayU/CCAvenue (REST + signed webhook), SMS gateway (DLT), SMTP/SendGrid/O365, Biometric CSV/DB sync, Tally Excel/XML export, University portal export.
- **Delivery Timeline (31 Weeks, Milestones `M1–M7`):** `W1` Initiation, `W2-W4` Requirements (`M1`), `W5-W7` Design (`M2`), `W8-W15` Sprints 1–4 (`M3`), `W16-W21` Sprints 5–7 (`M4`), `W22-W24` SIT/Perf/VAPT, `W18-W25` Parallel Data Migration, `W25-W26` UAT (`M5`), `W27` Training & Go-live (`M6`), `W28-W31` Hypercare (`M7`).
- **Acceptance Criteria Highlights:** `100%` RTM Must-have coverage, zero Critical/High defects/VAPT findings, `100%` data migration reconciliation, P1–P4 post-hypercare SLAs (`P1` 30 min response / 4 h resolution), and formal Change Request (Section 20) control.
