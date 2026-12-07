# CMS.Web/Areas/Portal/Models

## Overview
Strongly typed MVC ViewModel layer for the Portal area (`CMS.Web/Areas/Portal`). Wraps the selected student identifier, connectivity/status indicators, and `StudentPortalDashboardDto` for Razor views.

## Interface
- `PortalWorkspaceViewModel.cs:PortalWorkspaceViewModel` - `public sealed class` exposing `SelectedStudentId` (`long?`), `StatusMessage`, `ErrorMessage`, `ApiConnected`, and `Dashboard` (`StudentPortalDashboardDto`).

## Invariants
- `StatusMessage`, `ErrorMessage`, and `Dashboard` initialize to non-null defaults.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
