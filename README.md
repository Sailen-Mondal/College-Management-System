# College Management System (CMS)

Reference PRD/BRD: `CMS-PRD-BRD-001` (v1.0)

## Architecture & Locked Stack Decisions

- **Web UI Tier**: ASP.NET MVC 5 (.NET Framework 4.8) with Bootstrap 5.3 (White Liquid Glass UI)
- **Service & Core Tier**: ASP.NET Core REST API (.NET 10 LTS)
- **Data Access**: ADO.NET calling Microsoft SQL Server Stored Procedures (`usp_*`)
- **PDF Reporting**: QuestPDF
- **Attendance Alert Policy**: 7-day cooldown per threshold alert
- **Hosting Targets**: MonsterASP.NET (MVC 5 + SQL Server) and Render (.NET 10 API)

## Branch Strategy

- `main` - Integration and deployment baseline
- `sailen` - Sailen Mondal working branch
- `anushka` - Anushka (`Anuskadas564`) working branch

## Local Prerequisites

- Git (SHA-1 object format)
- GitHub CLI (`gh`)
- `sqlpackage`
- Visual Studio with .NET Framework 4.8 targeting pack and .NET 10 LTS runtime/SDK
