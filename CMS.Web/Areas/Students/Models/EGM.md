# CMS.Web/Areas/Students/Models

## Overview
Strongly typed MVC ViewModel layer for the Students area (`CMS.Web/Areas/Students`). Holds tab/search/selection state, status/error banners, master lookups, student directory results, Student 360 profile, and certificate records for Razor views.

## Interface
- `StudentsWorkspaceViewModel.cs:StudentsWorkspaceViewModel` - `public sealed class` exposing `ActiveTab` (default `"directory"`), `SearchTerm`, `SelectedStudentId`, `StatusMessage`, `ErrorMessage`, `ApiConnected`, `AcademicYears`, `Programs`, `Students`, `SelectedStudent360` (`Student360Dto`), and `Certificates`.

## Invariants
- All string and `List<T>` properties initialize to non-null defaults; `SelectedStudent360` defaults to `null`.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
