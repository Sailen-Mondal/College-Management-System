# CMS.Web/Areas/Attendance/Models

## Overview
Strongly typed MVC ViewModel layer for the Attendance area (`CMS.Web/Areas/Attendance`). Encapsulates workspace filter selections, status/error banners, and Module 07 Attendance DTO lists rendered by Razor views.

## Interface
- `AttendanceWorkspaceViewModel.cs:AttendanceWorkspaceViewModel` - `public class` containing `ApiConnected`, `StatusMessage`, `ErrorMessage`, `ActiveTab` (default `"rollcall"`), `SelectedAcademicYearId`, `SelectedTimetableEntryId`, `SelectedDate` (default `DateTime.UtcNow.Date`), `AcademicYears`, `TimetableEntries`, `Roster`, `Sessions`, `ShortageList`, `DailyAbsentees`, `EligibilitySummary`, `Condonations`, and `BiometricLogs`.

## Invariants
- String message properties and all nine DTO `List<T>` collections initialize to non-null defaults.
- `ActiveTab` defaults to `"rollcall"` and `SelectedDate` defaults to `DateTime.UtcNow.Date`.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
