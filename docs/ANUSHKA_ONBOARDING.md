# Co-Developer Setup & AI Agent Guide (For Anushka)

**Project:** College Management System (`CMS-PRD-BRD-001` v1.0)
**GitHub Repo:** `https://github.com/Sailen-Mondal/College-Management-System.git`
**Team:** Sailen Mondal (`Sailen-Mondal`) & Anushka (`Anuskadas564`)

---

## 1. Install These Tools on Your Windows Laptop (Exact Match With Sailen)

1. **Visual Studio 2022 or 2026 Community (Free):**
   - In Visual Studio Installer, tick **ASP.NET and web development**.
   - Under **Individual components**, tick:
     - `.NET Framework 4.8 targeting pack`
     - `.NET Framework 4.8 SDK`
     - `.NET Framework project and item templates` (MVC 5)
     - `SQL Server Data Tools` (SSDT)
     - `IIS Express` and `Web Deploy`
2. **.NET 10.0 SDK (LTS):**
   - Run in PowerShell: `winget install Microsoft.DotNet.SDK.10`
3. **Database Tools (Local SQL Server):**
   - **SQL Server 2019 or 2022 Developer Edition** (free) + **SQL Server Management Studio (SSMS)**.
   - Run in PowerShell: `dotnet tool install -g microsoft.sqlpackage`
4. **Git & GitHub CLI:**
   - Install **Git for Windows** (`winget install Git.Git`) and **GitHub CLI** (`winget install GitHub.cli`).
   - Run once in PowerShell (use your own name and GitHub email):
     ```powershell
     git config --global user.name "Anushka Das"
     git config --global user.email "<your-github-email>"
     git config --global core.autocrlf true
     git config --global init.defaultBranch main
     gh auth login
     ```

---

## 2. Clone the Project Cleanly (After Sailen Pushes Phase 0)

Accept the GitHub collaborator invite for `Anuskadas564`, wait for Sailen's green light, and run:

```powershell
mkdir D:\Repos -Force
git clone https://github.com/Sailen-Mondal/College-Management-System.git D:\Repos\CollegeManagementSystem
cd D:\Repos\CollegeManagementSystem
git checkout anushka
```

Then:
1. Copy `CMS.Web\Config\ConnectionStrings.Secrets.config.example`, `CMS.Web\Config\AppSettings.Secrets.config.example`, and `CMS.Api\appsettings.Local.json.example` (removing `.example`).
2. Sync your local SQL database: `.\scripts\sync-local-db.ps1 -ProvisionDevLogins`.

---

## 3. Copy-Paste Prompt for Anushka's AI Coding Agent

```text
You are helping Anushka develop the College Management System (CMS) on branch `<current-branch>` for module `<ModuleName>`. Read `GEMINI.md` and `docs/IMPLEMENTATION_PLAN.md` first.

STRICT PROJECT RULES (NEVER BREAK THESE):
1. Stack: `CMS.Web` is ASP.NET MVC 5 (.NET Framework 4.8) with Bootstrap 5.3 + `cms-liquid-glass.css` (NO Tailwind CSS). `CMS.Api`, `CMS.Business`, `CMS.DataAccess`, `CMS.Worker`, and `CMS.Tests` are .NET 10 LTS. `CMS.Models` is .NET Standard 2.0 pure POCOs with ZERO NuGet packages.
2. Database: Use ADO.NET (`Microsoft.Data.SqlClient`) calling Stored Procedures (`usp_<Module>_<Entity>_<Action>`) ONLY. NEVER install or use Entity Framework, Dapper, Hangfire, or raw inline SQL.
3. Code & UI Hygiene: Zero emojis anywhere (code, comments, UI, SQL, commits). Use clean `//` comments only (no `/// <summary>` XML tags). Include `Author: Anushka`, `Date`, and `Purpose` header comments on all new `.cs` and `.sql` files. Keep data tables/forms crisp white (`#FFFFFF`), never glass-on-glass.
4. FILE OWNERSHIP FENCE (CRITICAL):
   - You may ONLY edit files inside Anushka's assigned module:
     - `CMS.Web/Areas/<Module>/`
     - `CMS.Api/Controllers/<Module>/` and `CMS.Api/Modules/<Module>ModuleExtensions.cs`
     - `CMS.Business/<Module>/`
     - `CMS.DataAccess/<Module>/`
     - `CMS.Models/<Module>/`
     - `CMS.Database/<schema>/` and `CMS.Database/Scripts/PostDeployment/Seeds/<NN>_<Module>.sql`
     - `CMS.Tests/<Module>/`
   - In `CMS.Web.csproj` and `CMS.Database.sqlproj`, ONLY add new file entries inside the `<ItemGroup Label="...">` block belonging to `<Module>` (keep `.sql` seed scripts as `<None>`).
   - NEVER edit `Program.cs`, `_Layout.cshtml`, `RouteConfig.cs`, `BundleConfig.cs`, `Web.config`, `CMS.Models/Common/`, or any of Sailen's modules.
   - NEVER run `git commit` or `git push` yourself; wait for me to inspect changes and run `.\scripts\verify-guardrails.ps1` first.
```

---

## 4. Simple Daily Loop

1. `git checkout main && git pull`
2. `.\scripts\sync-local-db.ps1`
3. `git checkout -b feat/<module>-<task-name>`
4. Build with your AI agent using the scope fence above.
5. Verify: `git status`, `.\scripts\verify-guardrails.ps1`, `msbuild CollegeManagementSystem.sln`, `dotnet test CMS.Tests\CMS.Tests.csproj`.
6. Push your branch and open a Pull Request on GitHub for Sailen to squash-merge into `main`.
