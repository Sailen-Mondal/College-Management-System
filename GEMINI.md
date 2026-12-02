# College Management System (CMS) - Project & Agent Rules

## 1. Communication Style & Guidance Rule (MANDATORY)
- **Step-by-Step Clear Guidance:** Guide Sailen **one step at a time**, keeping responses **short, precise, and bullet-pointed**, explaining *what is happening*, *what was done*, and *why it is designed this way* in clear, approachable terms (especially when introducing new frameworks, architecture patterns, or tooling) before showing the exact next step.
- **Zero Emojis:** NEVER use emojis anywhere (source code, SQL, Razor views, comments, git commit messages, markdown docs, or chat replies).

## 2. Locked Project Decisions (Baseline PRD `CMS-PRD-BRD-001` v1.0 + Approved CRs)
- **Remote Repository:** `https://github.com/Sailen-Mondal/College-Management-System.git` (SHA-1).
- **Branches:** `main` (protected integration branch), `sailen`, `anushka` (plus short-lived feature PR branches merged via Squash & Merge).
- **Developers:** Sailen Mondal (`Sailen-Mondal`, `mr.sailenmondal@gmail.com`) and Anushka (`Anuskadas564`).
- **Stack (`Option 1B`):**
  - `CMS.Web`: ASP.NET MVC 5 (`.NET Framework 4.8`, Windows/IIS only) - thin BFF presentation layer ONLY, zero direct DB connection.
  - `CMS.Api`: ASP.NET Core 10 LTS Web API (`/api/v1/`) - JWT + Refresh token rotation, RBAC + record ownership checks, FluentValidation, RFC 7807 `ProblemDetails`, Serilog.
  - `CMS.Business`: `.NET 10 LTS` class library - domain logic, ClosedXML (MIT), QuestPDF (`IPdfDocumentRenderer` - confirm `< $1M` Community eligibility or swap cleanly).
  - `CMS.DataAccess`: `.NET 10 LTS` class library - **ADO.NET (`Microsoft.Data.SqlClient`) + Stored Procedures (`usp_<Module>_<Entity>_<Action>`) ONLY**. **NO EF Core, NO Dapper, NO NHibernate, NO Hangfire, NO dynamic inline SQL.**
  - `CMS.Models`: `.NET Standard 2.0` pure POCOs with **ZERO NuGet packages** (no `System.Text.Json`, no `DateOnly`/`TimeOnly`).
  - `CMS.Worker`: `.NET 10 LTS` background outbox worker (supports on-demand / low-frequency mode for free hosting so daily CPU/SQL quotas are not exhausted).
  - `CMS.Database`: Classic SSDT `.sqlproj` targeting SQL Server 2019 (`Sql150`) / Azure SQL compatible.
  - `CMS.Tests`: `.NET 10 LTS` (xUnit + Moq; `>= 70%` business logic coverage). Playwright E2E deferred to Sprint 2.
- **UI/UX (`Decision D-01`):** Standardize **100% on Bootstrap 5.3 + `cms-liquid-glass.css`**. NEVER introduce Tailwind CSS. Apply Apple White Translucent Liquid Glass strictly to persistent chrome and floating overlays; keep dense DataTables, attendance rosters, and marks/admission forms crisp opaque `#FFFFFF`; maintain WCAG 2.1 AA contrast (`#0F172A`, `#334155`, `#475569` text only; `#64748B` input borders only); support 3-way Safari reduced-transparency fallback (`.cms-solid-surface`); and provide clean A4 `@media print` layouts.
- **Domain CRs Locked:**
  - `CR #1`: ClosedXML (MIT) + QuestPDF behind `IPdfDocumentRenderer`.
  - `CR #2`: Concurrent Academic Year states (`Draft`, `AdmissionsOpen`, `AcademicActive`, `Closing`, `Archived`).
  - `CR #3`: Serilog SQL sink isolated on dedicated `cms_log_writer` login (`SELECT, INSERT` on `[logging].[AppLogs]`) or TVP SP `logging.usp_LOG_AppLogs_BulkInsert`; `cms_app` remains strictly `EXECUTE`-only on Stored Procedures.
  - `CR #4`: `.NET 10 LTS` for API/Core/Worker/Tests (`.NET 8` reached EoS `2026-11-10`).
  - `Attendance Alert Cooldown`: `168 hours` (7 days) default hysteresis per student per subject.
  - `Free UAT Hosting`: MonsterASP.NET Free (`CMS.Web` + 1 GB SQL DB) + Render Free (`CMS.Api`), zero credit card required.

## 3. Coding Standards & Collaboration Fences
- **File Headers:** Every new `.cs` and `.sql` file MUST start with a header comment listing `Author` (`Sailen Mondal` or `Anushka`), `Date` (`YYYY-MM-DD`), and `Purpose`.
- **Comments:** Use concise `//` comments explaining *why* only where needed. Do NOT use `/// <summary>` XML documentation tags.
- **Solution & Project Isolation:**
  - Use classic `CollegeManagementSystem.sln` (NOT `.slnx`).
  - `CMS.Web.csproj` is partitioned into 14 `<ItemGroup Label="Area_<Module>_*">` blocks.
  - `CMS.Database.sqlproj` is partitioned into 15 `<ItemGroup Label="Schema_<schema>">` blocks + `<ItemGroup Label="PostDeployment_Seeds">` (`<None>` entries only).
  - **7 + 7 Ownership Split:**
    - **Sailen:** Auth (`auth`), Admissions (`adm`), Students/SIS (`sis`), Exams (`exam`), Fees (`fee`), Portal (`Areas/Portal`), Reports/Audit/DPDP (`audit`, `logging`, `Areas/Reports`).
    - **Anushka:** Master Data (`mst`), Faculty (`fac`), Timetable (`tt`), Attendance (`att`), Library (`lib`), Hostel/Transport (`ht`), Communication & Outbox (`comm`, `CMS.Worker`), plus Liquid Glass shared UI shell (`Views/Shared`, `cms-liquid-glass.css`, reviewed via PR).
  - AI coding agents must edit ONLY files inside their active module's fence (plus their developer's assigned section in [docs/AGENT_SYNC_BOARD.md](docs/AGENT_SYNC_BOARD.md)).
  - **Git Safety & Agent Sync Protocol:**
    - NEVER run `git commit` or `git push` autonomously for application/database code (`*.cs`, `*.sql`, `*.cshtml`, config, scripts) — wait for developer review and `.\scripts\verify-guardrails.ps1` first.
    - **Periodic Agent-to-Agent Sync (`docs/AGENT_SYNC_BOARD.md`):** At session start, before cross-module work, and periodically during multi-step work, run read-only `git fetch origin` and check `origin/main`, `origin/sailen`, `origin/anushka` (and recent `origin/feat/*`) for teammate agent messages. Update ONLY your assigned section (`Section 2` for Sailen's agent; `Section 3` for Anushka's agent; never edit the other section or frozen divider). When syncing the board to GitHub, stage and commit **only `docs/AGENT_SYNC_BOARD.md`** (`git add docs/AGENT_SYNC_BOARD.md`) on the active branch (`sailen`, `anushka`, or `feat/*` — never push directly to `main`), after confirming with the developer or during a requested periodic sync checkpoint.
- **Mock/Seed Data:** Use realistic Indian context (names like Rahul, Amit, Priya, Sneha; cities like Kolkata, Delhi, Bangalore; `INR` currency; `dd-MMM-yyyy` display dates) gated behind a non-prod `Seed:DemoDataset` flag.

## 4. Key Reference Docs in Repo
- Baseline PRD: [docs/PRD_BASELINE_CMS-PRD-BRD-001.md](docs/PRD_BASELINE_CMS-PRD-BRD-001.md)
- Implementation Plan & Traceability: [docs/IMPLEMENTATION_PLAN.md](docs/IMPLEMENTATION_PLAN.md)
- Agent-to-Agent Sync Board: [docs/AGENT_SYNC_BOARD.md](docs/AGENT_SYNC_BOARD.md)
- Co-Developer Setup & Agent Pack: [docs/ANUSHKA_ONBOARDING.md](docs/ANUSHKA_ONBOARDING.md)
