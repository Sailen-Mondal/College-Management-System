# scripts

## Overview
Houses PowerShell 5.1 developer and CI guardrail scripts for building/publishing the `CMS.Database` SSDT project locally (`sync-local-db.ps1`) and validating architectural, security, collaboration-fence, and project-registration invariants across the repository (`verify-guardrails.ps1`).

## Interface
- `[sync-local-db.ps1:$Server]`, `$Database`, `$ProvisionDevLogins`: Script parameters defaulting to `"(localdb)\MSSQLLocalDB"`, `"CMS_Dev"`, and `$false`.
- `[sync-local-db.ps1:Find-VsWhere]`, `Find-VsInstallPath`, `Find-MSBuild`, `Find-SqlPackage`, `Invoke-SqlNonQuery`: Build-tool discovery and parameterized `System.Data.SqlClient` execution helpers.
- `[verify-guardrails.ps1:$RepoRoot]`: Optional repository root path parameter (defaults to parent of script directory).
- `[verify-guardrails.ps1:Get-RelativeUnixPath]`, `Get-RepoFiles`, `Get-LineNumberAtOffset`, `Remove-XmlComments`, `Remove-RazorAndHtmlComments`, `Remove-CSharpComments`, `Record-Check`: Traversal, comment-stripping, and 10-check reporting helpers.

## Invariants
- Both scripts enforce `Set-StrictMode -Version Latest` and `$ErrorActionPreference = 'Stop'`.
- `[sync-local-db.ps1]`: throws if `CMS.Database\CMS.Database.sqlproj`, `.dacpac`, `sqllocaldb.exe`, `MSBuild.exe`, or `sqlpackage.exe` is missing; publishes with `/p:DropObjectsNotInSource=True` and `/p:ExcludeObjectTypes=Users;Logins;RoleMembership`; uses `LocalDev.template.publish.xml` only for default `(localdb)\MSSQLLocalDB` + `CMS_Dev`; with `-ProvisionDevLogins`, creates `cms_app` and `cms_log_writer` logins (`CHECK_POLICY = OFF`, `CHECK_EXPIRATION = OFF`, env var or dev fallback password) and maps database users/roles.
- `[verify-guardrails.ps1]`: skips `.git`, `bin`, `obj`, `packages`, `.vs`, `TestResults`; enforces 10 checks: (1) zero `.slnx` files; (2) no tracked/unignored secret/local-config/non-template publish files; (3) zero emojis/dingbats (`[\uD800-\uDBFF][\uDC00-\uDFFF]` or `[\u2600-\u27BF]`); (4) zero `/// <summary` comments in `.cs`; (5) `Author:`, `Date:`, `Purpose:` headers in top 25 lines of `CMS.*` `.cs`/`.sql` files; (6) banned packages (`EntityFramework*`, `Dapper`, `NHibernate`, `Hangfire`, `EPPlus`, `tailwindcss`); (7) `SqlConnection`/`SqlClient` confined to `CMS.DataAccess` and `CMS.Tests` (and `System.Data.SqlClient` banned there); (8) zero `<PackageReference>` and no `DateOnly`/`TimeOnly`/`System.Text.Json` in `CMS.Models`; (9) all 14 `Area_<Module>_Compile` and `Area_<Module>_Content` ItemGroups synced with `CMS.Web/Areas/<Module>` on disk; (10) all 15 `Schema_*` ItemGroups and `PostDeployment_Seeds` synced with `CMS.Database` `.sql` files on disk.

## Side Effects
- `[sync-local-db.ps1]`: starts/creates LocalDB instance via `sqllocaldb.exe`, runs `MSBuild.exe` (writes under `CMS.Database\bin\Release`), runs `sqlpackage.exe` (modifies target SQL Server schema), and optionally executes `CREATE LOGIN` / `CREATE USER` / `ALTER ROLE` T-SQL against `master` and target database.
- `[verify-guardrails.ps1]`: performs read-only filesystem scans and `git ls-files` queries, writes check results to stdout, and exits `0` on pass or `1` on missing root or violations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/verify-guardrails.ps1`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
