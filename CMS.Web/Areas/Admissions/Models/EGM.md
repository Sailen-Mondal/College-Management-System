# CMS.Web/Areas/Admissions/Models

## Overview
Strongly typed MVC ViewModel layer for the Admissions area (`CMS.Web/Areas/Admissions`). Bundles tab state, search/filter inputs, API connectivity/status feedback, and `CMS.Models` Admissions DTO collections for Razor views.

## Interface
- `AdmissionsWorkspaceViewModel.cs:AdmissionsWorkspaceViewModel` - `public sealed class` holding `ActiveTab` (default `"scrutiny"`), `SelectedCycleId`, `TrackNo`, `TrackMobile`, `StatusMessage`, `ErrorMessage`, `ApiConnected`, `Cycles` (`List<AdmissionCycleDto>`), `Applications` (`List<AdmissionApplicationDto>`), `TrackedApplication` (`AdmissionApplicationDto`), and `Analytics` (`List<AdmissionAnalyticsItemDto>`).

## Invariants
- All string and `List<T>` properties initialize to non-null empty defaults (`string.Empty` or empty `List<T>`).
- `TrackedApplication` defaults to `null` until a status lookup succeeds.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
