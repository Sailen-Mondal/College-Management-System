# CMS.Web/Areas/MasterData/Models

## Overview
Strongly typed MVC ViewModel layer for the MasterData area (`CMS.Web/Areas/MasterData`). Bundles active tab state, status/error feedback, institution metadata, all Module 02 reference lists, and the latest bulk-import summary for Razor views.

## Interface
- `MasterDataWorkspaceViewModel.cs:MasterDataWorkspaceViewModel` - `public class` exposing `ApiConnected`, `StatusMessage`, `ErrorMessage`, `ActiveTab` (default `"years"`), `Institution` (`InstitutionProfileDto`), `AcademicYears`, `Departments`, `Programs`, `Courses`, `Sections`, `Regulations`, `FeeHeads`, `Holidays`, and `LastImportResult` (`MasterBulkImportResultDto`).

## Invariants
- `StatusMessage`, `ErrorMessage`, `ActiveTab`, `Institution`, and all eight `List<T>` collections initialize to non-null defaults; `LastImportResult` defaults to `null`.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
