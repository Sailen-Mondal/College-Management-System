# CMS.Web/Areas/Faculty/Models

## Overview
Strongly typed MVC ViewModel layer for the Faculty area (`CMS.Web/Areas/Faculty`). Holds workspace filter selections, payroll period defaults, status/error messages, and Module 05 DTO collections for Razor views.

## Interface
- `FacultyWorkspaceViewModel.cs:FacultyWorkspaceViewModel` - `public class` exposing `ApiConnected`, `StatusMessage`, `ErrorMessage`, `ActiveTab` (default `"profiles"`), `SelectedDepartmentId`, `SelectedAcademicYearId`, `SelectedFacultyId`, `PayrollYear` (default `2026`), `PayrollMonth` (default `10`), and 14 DTO lists (`Departments`, `AcademicYears`, `Courses`, `Sections`, `Directory`, `Profiles`, `Allocations`, `LeaveTypes`, `LeaveBalances`, `LeaveRequests`, `WorkloadItems`, `PayrollRows`, `FeedbackSummaries`, `FeedbackComments`).

## Invariants
- `StatusMessage`, `ErrorMessage`, `ActiveTab`, and all 14 `List<T>` collections initialize to non-null defaults; `PayrollYear` defaults to `2026` and `PayrollMonth` defaults to `10`.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
