# CMS.Web/Areas/Timetable/Models

## Overview
Strongly typed MVC ViewModel layer for the Timetable area (`CMS.Web/Areas/Timetable`). Holds view-type/filter selections, scope labels, reference lists, timetable grids, and substitute assignment collections for Razor views.

## Interface
- `TimetableWorkspaceViewModel.cs:TimetableWorkspaceViewModel` - `public class` exposing `ApiConnected`, `StatusMessage`, `ErrorMessage`, `ActiveTab` (default `"grid"`), `ViewType` (default `"section"`), `SelectedAcademicYearId`, `SelectedSemesterNumber`, `SelectedSectionId`, `SelectedFacultyId`, `SelectedRoomId`, `SelectedLabBatch`, `ViewScopeLabel` (default `"Weekly Timetable"`), `AcademicYears`, `Departments`, `Courses`, `Sections`, `FacultyDirectory`, `ApprovedLeaves`, `PeriodSlots`, `Rooms`, `Entries`, `AllEntries`, and `Substitutes`.

## Invariants
- All string properties and all 11 DTO `List<T>` collections initialize to non-null defaults.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
