# CMS.Web/Areas/HostelTransport/Models

## Overview
Strongly typed MVC ViewModel layer for the HostelTransport area (`CMS.Web/Areas/HostelTransport`). Bundles academic year selection, tab state, status/error messages, and Module 11 Hostel and Transport DTO collections for Razor views.

## Interface
- `HostelTransportWorkspaceViewModel.cs:HostelTransportWorkspaceViewModel` - `public sealed class` exposing `ActiveTab` (default `"hostels"`), `SelectedAcademicYearId`, `StatusMessage`, `ErrorMessage`, `ApiConnected`, `AcademicYears`, `Hostels`, `HostelRooms`, `HostelAllocations`, `HostelCharges`, `Routes`, `Stops`, `Vehicles`, and `TransportAllocations`.

## Invariants
- All string and `List<T>` properties initialize to non-null defaults; `ActiveTab` defaults to `"hostels"`.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
