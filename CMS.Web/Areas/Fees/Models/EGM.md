# CMS.Web/Areas/Fees/Models

## Overview
Strongly typed MVC ViewModel layer for the Fees area (`CMS.Web/Areas/Fees`). Holds active tab state, status/error feedback, API connectivity state, and Module 09 DTO lists for Razor views.

## Interface
- `FeeWorkspaceViewModel.cs:FeeWorkspaceViewModel` - `public sealed class` exposing `ActiveTab` (default `"demands"`), `StatusMessage`, `ErrorMessage`, `ApiConnected`, `AcademicYears`, `Programs`, `Structures`, `Demands`, `Payments`, and `Concessions`.

## Invariants
- All string and `List<T>` properties initialize to non-null defaults; `ActiveTab` defaults to `"demands"`.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
