## Summary

<!-- Briefly describe what this PR implements or fixes, including module name and PRD FR/NFR IDs. -->

- **Module / Area:**
- **Branch Type:** `feat/<module>-<slice>` / `fix/<module>-<bug>` / `contract/<topic>`
- **PRD / Plan Reference:**

## Changes Made

-

## Verification Performed

- [ ] `powershell -ExecutionPolicy Bypass -File scripts/verify-guardrails.ps1` passed with exit code 0
- [ ] `msbuild CollegeManagementSystem.sln -restore /m /p:Configuration=Release` built cleanly
- [ ] `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` published `.dacpac` cleanly
- [ ] `dotnet test CMS.Tests/CMS.Tests.csproj --configuration Release` passed with zero failures

## Definition of Done (IMPLEMENTATION_PLAN.md Section 6.3)

- [ ] Code stays strictly inside owner's 7-module fence (or `<150-line` approved `contract/` PR).
- [ ] All `.cs` and `.sql` files begin with `Author`, `Date`, `Purpose` header and use concise `//` comments only (zero `/// <summary>` XML tags).
- [ ] Zero direct SQL queries; all DB access runs through parameterized `usp_<MOD>_<Entity>_<Action>` Stored Procedures via `CMS.DataAccess`.
- [ ] API endpoints enforce `[Authorize(Policy = ...)]`, record-level ownership, `FluentValidation`, and RFC 7807 `ProblemDetails` inside `ApiEnvelope<T>`.
- [ ] MVC views use Bootstrap 5.3 + `cms-liquid-glass.css` (opaque `#FFFFFF` tables/forms, WCAG 2.1 AA contrast, zero emojis).
- [ ] New `.cs`/`.cshtml` files in `CMS.Web/Areas/<Module>/` are registered inside `<ItemGroup Label="Area_<Module>_*">`, and `.sql` files in `CMS.Database` are registered inside `<ItemGroup Label="Schema_*">` (or `<None>` under `PostDeployment_Seeds`).
- [ ] `docs/AGENT_SYNC_BOARD.md` updated in owner's section if cross-module contracts or milestone status changed.
