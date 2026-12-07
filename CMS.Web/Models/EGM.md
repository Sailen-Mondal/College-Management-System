# CMS.Web/Models

## Overview
Root ViewModel definitions for non-Area MVC views in `CMS.Web`. Represents the landing workspace dashboard metadata, API connection status, and the 14-module readiness matrix.

## Interface
- `HomeDashboardViewModel.cs:ModuleReadinessItem` - `public class` exposing `Sequence`, `ModuleName`, `Description`, `AreaName`, and `Category`.
- `HomeDashboardViewModel.cs:HomeDashboardViewModel` - `public class` exposing `InstitutionName`, `AcademicSessionLabel`, `DisplayDateFormatted`, `CurrencyCode`, `ApiConnected`, and `Modules` (`IList<ModuleReadinessItem>`).

## Invariants
- `Modules` initializes to a non-null empty `List<ModuleReadinessItem>`.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
