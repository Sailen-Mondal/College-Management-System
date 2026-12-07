# CMS.Web/Areas/Exams/Models

## Overview
Strongly typed MVC ViewModel layer for the Exams area (`CMS.Web/Areas/Exams`). Aggregates exam cycle selection, status/error banners, cycle analytics, and Module 08 DTO collections for Razor views.

## Interface
- `ExamWorkspaceViewModel.cs:ExamWorkspaceViewModel` - `public sealed class` exposing `ActiveTab` (default `"datesheet"`), `SelectedCycleId`, `StatusMessage`, `ErrorMessage`, `ApiConnected`, `Types` (`List<ExamTypeDto>`), `Cycles` (`List<ExamCycleDto>`), `DateSheet` (`List<ExamDateSheetItemDto>`), `HallTickets` (`List<HallTicketDto>`), `Marks` (`List<ExamMarkDto>`), `Results` (`List<StudentSemesterResultDto>`), `Analytics` (`ExamAnalyticsDto`), and `Students` (`List<StudentProfileDto>`).

## Invariants
- `ActiveTab` defaults to `"datesheet"`, `StatusMessage`/`ErrorMessage` default to `string.Empty`, and all DTO lists initialize non-null.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
