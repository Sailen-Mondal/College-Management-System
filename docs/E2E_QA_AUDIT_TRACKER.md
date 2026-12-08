# College Management System - Full E2E QA Audit Tracker

**Audit Date:** 2026-12-07
**Audit Scope:** Live sequential browser audit of `http://localhost:54380` (with `CMS.Api` on `https://localhost:7145` / `http://localhost:5145`) at Desktop (`1440x900`) and Mobile (`390x844`).
**Mode:** Read-only tracking checkpoint (no fixes applied yet — preserved for next agent / next session).
**Roles Covered:** Guest, Student (`student.sneha` / `Sneha Mukherjee`), Principal (`principal.ananya` / `Dr. Ananya Chatterjee`).
**Console & HTTP Health:** `0` uncaught JS errors, `0` console errors, and `0` HTTP `>= 400` responses observed during the sequential Batch A & Batch B audit runs.

---

## 1. Prioritized Defect Backlog (Fix Next)

| ID | Severity | Area / Route | Observed Issue & Repro Steps | Impact / Notes |
|---|---|---|---|---|
| **QA-01** | **P1 - Functional / Data Logic** | `/Exams?tab=halltickets` vs `/Attendance` & `/Portal` | **Cross-module attendance eligibility contradiction:** `/Attendance?tab=eligibility` and Sneha's `/Portal` show `VITM26CSE004 (Sneha Mukherjee)` as `50.00% (Detained, Min 75% req.)`, yet `/Exams?tab=halltickets` lists her hall ticket row as `80.00% (Eligible)` (`Fees Cleared: Overridden`), and Sneha can download `cms-hall-ticket-1-1004.pdf` (`42,121 bytes`, HTTP `200`) from `/Portal` while marked Detained. | Detained students can still download an exam hall ticket PDF, and Exam vs Attendance surfaces show conflicting percentages (`80.00%` vs `50.00%`). |
| **QA-02** | **P1 - Security / Role Exposure** | `/Library` (logged in as Student `student.sneha`) | **Staff/Librarian write forms exposed to Student role:** Signed in as `student.sneha`, `/Library?tab=opac` renders the `Add / Update Catalogue Title` form and `/Library?tab=circulation` renders the `Issue Copy by Member and Barcode` (`Issue Book`) form. | Students should only see OPAC search, their own loans/reservations/fines, and student-safe actions in the UI. |
| **QA-03** | **P1 - Functional** | `/Portal` (Student `Pay Online`) | **Online fee payment fails on pending demand:** Clicking `Pay Online` (`demandId=11`, `DEM-EXAM-SEM1-1-1004`, `2,500.00 INR`) and confirming `"Simulate online UPI payment of 2,500.00 INR for DEM-EXAM-SEM1-1-1004?"` returns HTTP `200` to `/Portal?studentId=1004` with warning `"Unable to complete online payment (verify permissions or demand balance)."` and leaves status `Pending`. | Students cannot complete online fee payments from `/Portal`. |
| **QA-04** | **P1 - Functional** | `/Auth/Account/Login` (Principal redirect) | **Principal login lands on `/Portal` showing Student #1:** Signing in via `Principal (ananya)` autofill redirects to `http://localhost:54380/Portal` showing Student `Rahul Sharma (VITM26CSE001)` (`100.00%`, `0.00 INR`, `1 book(s)`) instead of `/` (`Campus Home`) or an executive/admin landing page. | Confusing first impression for Principal/Admin staff immediately after sign-in. |
| **QA-05** | **P1 - Functional** | `/Admissions?tab=scrutiny` | **All 5 status filter chips do nothing:** Clicking `All`, `Submitted`, `Verified`, `Shortlisted`, or `Admitted` (`.cms-filter-chip`) leaves all `15/15` table rows visible. Live DOM check showed `data-filter`, `data-status`, and `onclick` are all `null` on those buttons. (Note: text search e.g. `'Arjun'` works cleanly: `15 -> 1` visible row.) | Scrutiny officers cannot filter applications by stage using the status chips. |
| **QA-06** | **P1 - Functional / Route Binding** | `/Reports` (Audit Log Viewer) | **`Action` filter binds `"Index"` from MVC route data and returns 0 entries:** On initial load of `/Reports`, the `Action` input (`name="action"`) defaults to `"Index"`, yielding `Matching Entries: 0` (`"No audit log entries matched the selected filters."`). Clicking `Reset` restores `action="Index"`. Even clearing `action=` and submitting returns `0` audit log entries. | Audit Log Viewer appears empty on open and needs both route-binding fix (`action` field name collision with MVC route token `{action}`) and audit query/seed check. |
| **QA-07** | **P1 - Functional** | `/Auth/Account/ChangePassword` & `/Auth/Account/ResetPassword` | **Password `Show`/`Hide` toggles are non-functional:** Clicking all 3 `Show` buttons on `/Auth/Account/ChangePassword` and both `Show` buttons on `/Auth/Account/ResetPassword` leaves `<input type="password">` unchanged and button label stuck on `Show`. *(On `/Auth/Account/Login`, `Show`/`Hide` works properly.)* Check `data-cms-toggle-password="#CurrentPassword"` vs `#NewPassword` (leading `#` mismatch against `document.getElementById`). | Users cannot reveal typed passwords on Change Password or Reset Password screens. |
| **QA-08** | **P2 - Navigation Consistency** | `/Auth/Account/ChangePassword` | **Inconsistent sidebar navigation menu:** As `student.sneha`, `/Auth/Account/ChangePassword` renders `Timetable`, `Attendance`, `Exams and Results`, `Fees and Finance`, `Library`, `Communication`, and `Student Portal` (omitting `Admissions`), whereas `/`, `/Portal`, `/Admissions`, `/Library`, and `/Communication` render only Sneha's 4 authorized modules (`Admissions`, `Library`, `Communication`, `Student Portal`). | Sidebar links jump inconsistently when visiting Account Settings. |
| **QA-09** | **P2 - Functional / UX Feedback** | `/Admissions?tab=track` | **Silent no-op on invalid tracking number:** Submitting `ADM99-INVALID` with `+910000000000` returns HTTP `200` at `/Admissions?tab=track&trackNo=ADM99-INVALID&trackMobile=%2B910000000000` with **no error, warning, or "not found" banner**. | Applicants typing a wrong application number or mobile see no feedback explaining why nothing appeared. |
| **QA-10** | **P2 - UX / Click Behavior** | `/` (Guest desktop navbar `1440x900`) | **Clicking desktop navbar flyout triggers toggles them shut:** Hovering (`mouseenter`) over `Admissions`, `Programs`, `Campus Life`, or `Portals` opens the mega-flyout, and clicking immediately closes it (`aria-expanded="false"`). Keyboard `Enter` opens cleanly. | Mouse users who click top-level nav links instead of hovering see the menu flash shut. |
| **QA-11** | **P2 - Mobile Layout & A11y (`390x844`)** | `/`, `/Portal`, `/Admissions`, `/Students`, `/Timetable`, `/HostelTransport`, `/Communication` | **Multiple mobile clipping and overflow defects at `390x844`:**<br>- **Guest `/`:** `#cmsPublicMobileMenu` drawer measures `400px` wide inside the `390px` viewport, pushing `Close` (`x: 680`), `Toggle High-Contrast Solid Mode` (low contrast gray-on-gray), and `Sign In` offscreen.<br>- **Authenticated `/` & `/Portal` topbar:** `Campus Notices and Helpdesk` bell (`x=373..420`) and `Solid Mode` (`x=428..544`) clip past the `390px` right edge.<br>- **Tables / inline filters pushing action buttons offscreen on `390x844`:** `/Portal` (`Fee Demands` wrapper `657.22px`, table `830.20px`, `Pay Online` at `x=753.73`), `/Admissions?tab=scrutiny` (`787px` table, `Confirm Admission` at `x=674.16`), `/Students` (`581.9px` table, `Student 360` at `x=533.78`), `/Timetable` (`Deactivate` at `x=919.42`), `/HostelTransport` (`Vacate` at `x=361.45+68.3` and `x=438+68.3`), `/Communication` (Notices inline `Filter` clipped at `x=379.45..438.81`, plus `View`/`Archive`/`Complete`/`Cancel`/`Open` row buttons at `x=625..925`). | Mobile users lose topbar controls off the right edge and must hunt horizontally inside clipped containers for primary row actions. |
| **QA-12** | **P2 - Visual / Clarity** | `/Admissions?tab=scrutiny` | **Missing stage labels on quota summary cards:** All 5 summary cards above `Generate Merit Allocation` display identical titles (`BTECH-CSE · ADM-2026-CSE`) with counts (`2`, `7`, `3`, `2`, `1`) and `Verified / Admitted`, without naming which status/category each card counts. | Staff cannot tell what each summary card represents. |
| **QA-13** | **P3 - Visual Animation / CSS** | `/Communication` | **Transient overlap during Bootstrap Collapse animation:** Clicking `+ Send Alert`, `+ Raise Ticket`, or `+ Add Template` briefly shows the expanding form overlapping behind the card below during transition; once settled, layout resolves cleanly with `0` overlapping element pairs. | Minor visual flicker while collapsible forms animate open. |
| **QA-14** | **P3 - Code / Markup Hygiene & Empty Analytics States** | `/` (Guest & Auth), `/Exams`, `/Reports/Mis`, `/Faculty` | - **Hidden empty `<img>` tags on `/`:** 2 hidden `<img>` elements have `src=""`.<br>- **`/Faculty` `Print A4 Summary` button:** Inline `onclick` attribute is `null` (verify handler before fixing).<br>- **`/Exams` fixed cycle & empty results:** Tab links hardcode `cycleId=1` (no cycle dropdown), `CBCS Results & Analytics` shows `0` results.<br>- **`/Reports/Mis` zero-width empty chart bars:** `Admissions Conversion Funnel` bars render `0` width (`0 admitted`) and `BBA-GEN`/`BTECH-ECE` enrollment bars render `0` (`0 enrolled`). | Low impact; worth cleaning up markup and seeding/testing exam results + multi-program admissions for demo completeness. |

---

## 2. Full Module-by-Module & Button Coverage Matrix

### A. Guest / Public Surface
| Area | Tested Controls, Tabs & Flows | Desktop (`1440x900`) | Mobile (`390x844`) | Status |
|---|---|---|---|---|
| **Guest Landing (`/`)** | Initial load (HTTP `200`, 10 visible images OK, 2 hidden `src=""`), hash anchors (`#programs`, `#innovation`, `#campus-life`, `#campus-hero`, `#campus-spotlight`), header/hero/tile/footer links, `#campus-spotlight` prev/next/4 dots, footer `Solid Mode`, hover flyouts (`8/9/6/8` links) vs click bug | PASS (except nav click-to-close) | FAIL (`#cmsPublicMobileMenu` `400px` offcanvas clips controls) | **Bugs QA-10, QA-11, QA-14** |
| **Public Admissions (`/Admissions` & `?tab=track`)** | Guest hides Scrutiny tab; HTML5 `required` blocks empty Apply & Upload Document; valid application created `ADM26-001-0015` -> redirected to track; track `ADM26-001-0015`/`+919800000099` (`Pending`) -> confirm & click `Pay Application Fee` -> HTTP `200` (`Paid`, ref `RZP-ADM-20261207121615`); invalid track `ADM99-INVALID` silent | PASS (except invalid track silent) | PASS (`375px` width, `0` clipped buttons) | **Bug QA-09** |

### B. Authentication & Account Recovery
| Area | Tested Controls, Tabs & Flows | Desktop (`1440x900`) | Mobile (`390x844`) | Status |
|---|---|---|---|---|
| **Login (`/Auth/Account/Login`)** | All 6 `Development Demo Accounts` autofill buttons (`Principal`, `Registrar`, `Faculty`, `Student`, `Super Admin`, `Accountant`), `Show`/`Hide` password toggle, wrong-password alert (`"Invalid username/email or password."`), `Forgot password?` link | PASS | Not flagged (Login layout clean; Principal redirect to `/Portal` flagged) | **Bug QA-04** |
| **Forgot Password (`/Auth/Account/ForgotPassword`)** | HTML5 required validation on empty submit, valid submit (`student.sneha`) -> redirects with sandbox OTP banner, `Back to Sign In` | PASS | PASS (`0` overflow) | **PASS** |
| **Reset Password (`/Auth/Account/ResetPassword`)** | Fields + buttons render, `Show new password` & `Show confirm password` toggles broken (no-op) | FAIL (toggles) | PASS (`0` overflow) | **Bug QA-07** |
| **Change Password (`/Auth/Account/ChangePassword`)** | All 3 `Show` toggles broken (no-op); student sidebar displays wrong module list | FAIL | N/A | **Bugs QA-07, QA-08** |
| **Logout (`/Auth/Account/Logout`)** | `Sign Out` redirects to `/Auth/Account/Login?reason=loggedout`; subsequent `/Portal` redirects to Login | PASS | N/A | **PASS** |

### C. Student Session (`student.sneha` / `Sneha Mukherjee`)
| Area | Tested Controls, Tabs & Flows | Desktop (`1440x900`) | Mobile (`390x844`) | Status |
|---|---|---|---|---|
| **Student Home (`/`)** | Stats (`4` modules, `2026-27`, `Connected`), 7-item drawer | PASS | FAIL (topbar bell & `Solid Mode` clip past `390px`) | **Bug QA-11** |
| **Student Portal (`/Portal`)** | Profile banner (`VITM26CSE004`, `50.00% Detained`, `47,500.00 INR` due), `Hall Ticket PDF` (`42,121 B`, downloaded despite Detained), `Bonafide PDF` (`43,300 B` HTTP `200`), `Pay Online` (warning error), `Request Contact / Profile Correction` (empty validation + valid submit OK) | FAIL (`Pay Online`, Detained Hall Ticket) | FAIL (topbar clip + `830px` table overflow) | **Bugs QA-01, QA-03, QA-11** |
| **Student Library (`/Library`)** | All 4 tabs (`opac`, `circulation`, `reservations`, `fines`), search (`Algorithms` -> `1`), `Reset` -> `20`, `Export Excel` (`8,569 B`); Librarian add/issue forms visible to Student | FAIL (staff forms visible) | N/A | **Bug QA-02** |
| **Student Communication (`/Communication`)** | `Notices`, `Notifications (2)`, `Calendar (4)`, `Helpdesk`; notice filter & `View`; `+ Raise Ticket` empty validation + valid ticket submit (`HDK-2026-000003`) | PASS (transient collapse animation overlap) | See Principal Communication mobile check | **Bug QA-13** |

### D. Principal / Admin Modules (`principal.ananya` / `Dr. Ananya Chatterjee`)
| Area | Tested Controls, Tabs & Flows | Desktop (`1440x900`) | Mobile (`390x844`) | Status |
|---|---|---|---|---|
| **Admin Shell & Home (`/`)** | `Solid Mode`, workspace filter (`14 -> 1`), `Ctrl+K` Quick Jump, bell link, Print button, 17 sidebar links, session persists across `/Auth?tab=users` -> `/` | PASS | FAIL (topbar bell & `Solid Mode` clip past `390px`) | **Bug QA-11** |
| **Auth & RBAC (`/Auth`)** | All 4 tabs (`users`: 7, `roles`: 11, `sessions`: 2-3, `history`: 6), `Edit` -> `Edit User #7`, search `'ananya'` -> `1` | PASS | N/A | **PASS** |
| **Master Data (`/MasterData`)** | All 6 tabs (`years`: 2, `structure`: 7, `curriculum`: 6, `grading`: 1, `finance`: 10, `institution`), `departments` Excel template download (`6,570 B`) | PASS | N/A | **PASS** |
| **Admissions Scrutiny (`/Admissions?tab=scrutiny`)** | All 3 tabs HTTP `200`; search `'Arjun'` (`15 -> 1`); `Verify` (`ADM26-001-0015` -> `Verified`); 5 status chips non-functional; 5 quota cards missing stage labels | FAIL (chips, card labels) | FAIL (`Confirm Admission` buttons offscreen at `674px`) | **Bugs QA-05, QA-11, QA-12** |
| **Students / SIS (`/Students`)** | All 4 tabs (`directory`: 25, `student360`: `1001`, `promotion`, `certificates`); search `'Sneha'`/`Reset`; `Export Excel` (`8,705 B`); `Issue PDF` (`cms-Bonafide-1001.pdf`, `42,069 B` HTTP `200`) | PASS | FAIL (`Student 360` buttons at `533.78px` in table scroll) | **Bug QA-11** |
| **Faculty & Staff (`/Faculty`)** | All 6 tabs (`Profiles`: 12, `Allocations`: 5, `Leaves`: 2, `Workload`: 12, `Payroll`, `Feedback`); `Filter faculty...` (`'Arindam'` -> `1`); `+` expandables clean; `Export Payroll XLSX` (`7,652 B`); `Print A4 Summary` has null inline `onclick` | PASS (minor Print check) | PASS (`0` clipped buttons) | **Bug QA-14** |
| **Timetable (`/Timetable`)** | All 5 tabs (`grid`: 9, `schedule`, `periods`: 8, `rooms`: 6, `substitutes`: 1); `+` expandables clean; `By Faculty` filter; `/Timetable/Home/Print` (HTTP `200`); `Export PDF` (`46,288 B`) | PASS | FAIL (9 `Deactivate` buttons at `x=919.42px`) | **Bug QA-11** |
| **Attendance (`/Attendance`)** | All 4 tabs; `Load Roster` (2 students); `P/A/L/O` pills & `Mark All Present (P)`; `ExportMonthlyExcel` (`cms-attendance-2026-12.xlsx`, `6,608 B`) | PASS | PASS (`0` clipped buttons) | **PASS** |
| **Exams & Results (`/Exams`)** | All 4 tabs (`datesheet`: 1, `halltickets`: 3, `marks`: 10, `results`: 0); `Hall Ticket PDF` (`41,201 B`); `VITM26CSE004` shows `80.00% Eligible` vs `50% Detained` in Attendance; hardcoded `cycleId=1` | FAIL (eligibility mismatch) | PASS (`0` clipped buttons) | **Bugs QA-01, QA-14** |
| **Fees & Finance (`/Fees`)** | All 3 tabs (`demands`: 50, `payments`, `concessions`); demand auto-fill (`#FeeAmountInr` -> `2500.00`); `Mode = Cheque` shows `#FeeInstrumentNo`; status filter (`50/16/34`) & search (`'Sneha'` -> `2`); `Outstanding Excel` (`9,211 B`), `PDF` receipt (`44,980 B`), `Tally XML` (`3,387 B` HTTP `200`) | PASS | PASS (`0` clipped buttons) | **PASS** |
| **Hostel & Transport (`/HostelTransport`)** | All 3 tabs (`Hostels & Beds`: 2/2, `Hostel & Mess Charges`, `Transport`: 2/1) | PASS | FAIL (`Vacate` buttons clip past `390px`) | **Bug QA-11** |
| **Communication (`/Communication`)** | All 7 tabs (`notices`: 3, `notifications`: 0, `events`: 4, `helpdesk`: 3, `outbox`: 5, `templates`: 8, `sandbox`: 0); category filter (`Examination` -> `1`); all 5 `+` forms settle cleanly after brief collapse animation overlap | PASS (animation flicker) | FAIL (`Filter` button & row actions clip past `390px`) | **Bugs QA-11, QA-13** |
| **Reports & Audit (`/Reports`)** | `Print A4 Report` (`window.print()`); Module filter updates URL; `Action` defaults to `"Index"` (and `Reset` restores `"Index"`); returns `0` entries even with cleared action | FAIL (`Action="Index"`, 0 entries) | PASS (`0` clipped buttons) | **Bug QA-06** |
| **MIS & NAAC (`/Reports/Mis`)** | Stats (`25` students, `12` faculty, `360,000.00 INR`), NAAC filter (`'CSE'` -> `1`), `NAAC Excel` (`6,816 B`), `NAAC PDF` (`42,073 B`); CSS progress bars (`0` width on unpopulated programs/admitted funnel) | PASS (minor empty bars) | PASS (`0` clipped buttons) | **Bug QA-14** |

---

## 3. Handoff Notes for Next Agent (Another Device)

1. Sync local DB after pulling `main` so the expanded seed dataset loads into SQL LocalDB:
   ```powershell
   git checkout main
   git pull origin main
   .\scripts\sync-local-db.ps1 -ProvisionDevLogins
   ```
2. Start `CMS.Api` and `CMS.Web` and begin fixing `docs/E2E_QA_AUDIT_TRACKER.md` items in priority order:
   - Batch 1 (`P1`): `QA-01` .. `QA-07`
   - Batch 2 (`P2`/`P3`): `QA-08` .. `QA-14`
3. Note on untested destructive mutations (left clean intentionally during audit):
   - Roll-call `Save` POST, Exam marks save/publish POST, Offline Fee recording/Concession apply POST, Hostel allocate/vacate POST, Bulk Semester Promotion POST, and Public `Upload Document` binary POST were intentionally not submitted to avoid mutating seed state before handoff.

---

## 4. Resolution Log (`2026-12-07`, Branch `anushka`)

All prioritized items `QA-01` through `QA-14` have been fixed and verified:

- **QA-01 (Fixed):** Updated `08_Exams_Seed.sql` so Sneha Mukherjee (`1004`) reflects `50.00%` (`Detained`) / `BlockedBoth` (removing the stale `Medical condonation approved` override), gated `/Portal` `Hall Ticket PDF` strictly on `Issued` tickets (`Hall Ticket Withheld` pill otherwise), and added live attendance verification in `ExamService.RenderHallTicketPdfAsync`.
- **QA-02 (Fixed):** Added `CanManageLibrary` role gating (`SUPER_ADMIN`, `PRINCIPAL`, `REGISTRAR`, `LIBRARIAN`) in `CMS.Web/Areas/Library` (`HomeController`, `LibraryWorkspaceViewModel`, `Views/Home/Index.cshtml`) to hide staff book/issue/return/fine forms from students while preserving student self-service reservations and active loan renewal.
- **QA-03 (Fixed):** Updated `Portal/Controllers/HomeController.cs` (`PayDemandOnline`) to send `PaymentMode = "Online"`, and updated `FeeService.RecordPaymentAsync` to permit `STUDENT`/`PARENT` `Online` payments strictly for their own or linked-ward demands.
- **QA-04 (Fixed):** Updated `AccountController.RedirectToLocal` (with `User.IsInRole` fallback) so non-Student/non-Parent roles signing in with `returnUrl=/Portal` land on `/` (`Campus Home`).
- **QA-05 & QA-12 (Fixed):** Co-located the `/Admissions?tab=scrutiny` search filter inside the queue panel, hardened `cms-shell.js` table/chip scope lookup, and displayed `@item.Category` on all 5 quota summary cards.
- **QA-06 (Fixed):** Renamed `/Reports` filter parameter from `action` to `auditAction` (avoiding MVC `{action}` route token collision with `"Index"`) while keeping `action=` in the API query string, and added an idempotent baseline entry in `14_ReportsAudit_Menu_Seed.sql`.
- **QA-07 (Fixed):** Normalized `data-cms-toggle-password` in `ChangePassword.cshtml`, `ResetPassword.cshtml`, and `cms-shell.js` (`replace(/^#/, "")`).
- **QA-08 (Fixed):** Removed the divergent `ViewBag.SidebarMenu` override in `AccountController.ChangePassword` so student sidebar navigation is consistent across all pages.
- **QA-09 (Fixed):** Added a visible warning banner on `/Admissions?tab=track` when a submitted application number + mobile yields no match.
- **QA-10 (Fixed):** Added `openedByClickKey` state tracking in `cms-shell.js` `initAppleGlobalFlyout` so clicking a hover-opened trigger pins the flyout open instead of toggling it shut.
- **QA-11 & QA-13 (Fixed):** Constrained `.cms-glass-drawer` width (`min(88vw, 340px)`), tightened mobile navbar (`< 576px`), wrapped inline filter forms, hid secondary table columns at `< 768px` (`< 576px` for Portal Status), and moved `mb-3` inside `.collapse` panels with `.collapse.collapsing { overflow: hidden; }`.
- **QA-14 (Fixed):** Verified `0` `img[src=""]` tags on `/`, verified `/Faculty` `Print A4 Summary` (`data-cms-action="print"`), added an Exam Cycle selector on `/Exams` + seeded sample result for `1001` in `08_Exams_Seed.sql`, and seeded `Admitted` status on `ADM26-001-0012` in `03_Admissions_Seed.sql` so `/Reports/Mis` conversion funnel renders non-zero bars.
