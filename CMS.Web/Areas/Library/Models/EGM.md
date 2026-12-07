# CMS.Web/Areas/Library/Models

## Overview
Strongly typed MVC ViewModel layer for the Library area (`CMS.Web/Areas/Library`). Holds OPAC search terms, active tab state, status/error banners, and Module 10 Library DTO lists for Razor views.

## Interface
- `LibraryWorkspaceViewModel.cs:LibraryWorkspaceViewModel` - `public sealed class` exposing `ActiveTab` (default `"opac"`), `SearchTerm`, `StatusMessage`, `ErrorMessage`, `ApiConnected`, `Books`, `Copies`, `Policies`, `Members`, `Loans`, `Reservations`, and `Fines`.

## Invariants
- All string and `List<T>` properties initialize to non-null defaults; `ActiveTab` defaults to `"opac"`.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
