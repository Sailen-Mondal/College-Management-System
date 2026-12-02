# College Management System (CMS)

Baseline PRD/BRD: `CMS-PRD-BRD-001` v1.0 ([docs/PRD_BASELINE_CMS-PRD-BRD-001.md](docs/PRD_BASELINE_CMS-PRD-BRD-001.md))

## Documentation

- [GEMINI.md](GEMINI.md) - Project rules, stack constraints, and coding standards
- [docs/IMPLEMENTATION_PLAN.md](docs/IMPLEMENTATION_PLAN.md) - Master architecture, module ownership, integration contracts, and delivery roadmap
- [docs/AGENT_SYNC_BOARD.md](docs/AGENT_SYNC_BOARD.md) - Shared agent-to-agent communication and periodic sync board
- [docs/ANUSHKA_ONBOARDING.md](docs/ANUSHKA_ONBOARDING.md) - Co-developer workstation setup and daily Git workflow

## Solution Architecture (8 Projects)

- `CMS.Web` - ASP.NET MVC 5 (`.NET Framework 4.8`), thin BFF presentation layer, Bootstrap 5.3 + `cms-liquid-glass.css` (zero direct DB access)
- `CMS.Api` - ASP.NET Core 10 LTS REST API (`/api/v1/`), JWT + refresh rotation, RBAC + ownership guards, FluentValidation, `ProblemDetails`, Serilog
- `CMS.Business` - `.NET 10 LTS` domain logic, ClosedXML (MIT), QuestPDF behind `IPdfDocumentRenderer`
- `CMS.DataAccess` - `.NET 10 LTS` ADO.NET (`Microsoft.Data.SqlClient`) executing SQL Stored Procedures (`usp_*`) only
- `CMS.Models` - `.NET Standard 2.0` pure dependency-free POCOs
- `CMS.Worker` - `.NET 10 LTS` background outbox worker (`[comm].[OutboxJobs]`, 7-day attendance alert cooldown, async PDF/email/SMS)
- `CMS.Database` - Classic SSDT `.sqlproj` targeting SQL Server 2019+ (`Sql150`)
- `CMS.Tests` - `.NET 10 LTS` (xUnit + Moq) unit, API contract, and LocalDB SP integration tests

## Team Module Ownership (7 + 7 Split)

- **Sailen Mondal (`Sailen-Mondal`):** Auth (`auth`), Admissions (`adm`), Students/SIS (`sis`), Exams (`exam`), Fees (`fee`), Portal (`Areas/Portal`), Reports/Audit/DPDP (`audit`, `logging`, `Areas/Reports`)
- **Anushka Das (`Anuskadas564`):** Master Data (`mst`), Faculty (`fac`), Timetable (`tt`), Attendance (`att`), Library (`lib`), Hostel/Transport (`ht`), Communication & Outbox (`comm`, `CMS.Worker`), plus Liquid Glass shared UI shell (`Views/Shared`)

## Branch Strategy

- `main` - Protected integration baseline (PR + Squash & Merge)
- `sailen` - Sailen Mondal integration branch
- `anushka` - Anushka Das integration branch
- `feat/<module>-<slice>`, `fix/<module>-<bug>`, `contract/<topic>` - Short-lived PR branches
