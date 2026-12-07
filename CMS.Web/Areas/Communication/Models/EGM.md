# CMS.Web/Areas/Communication/Models

## Overview
Strongly typed MVC ViewModel layer for the Communication area (`CMS.Web/Areas/Communication`). Carries capability flags, search filters, active tab selection, and DTO collections for notices, notifications, events, helpdesk tickets, outbox jobs, templates, and SMS sandbox messages.

## Interface
- `CommunicationWorkspaceViewModel.cs:CommunicationWorkspaceViewModel` - `public class` containing `ApiConnected`, `CanManageCommunication`, `CanViewOutboxAdmin`, `StatusMessage`, `ErrorMessage`, `ActiveTab` (default `"notices"`), `FilterCategory`, `FilterStatus`, `SearchTerm`, `SelectedNoticeId`, `SelectedTicketId`, `UnreadNotificationCount`, `Notices`, `SelectedNotice`, `Notifications`, `Events`, `Tickets`, `SelectedTicketDetail`, `OutboxJobs`, `Templates`, `SmsSandboxMessages`, `Departments`, `Programs`, and `AcademicYears`.

## Invariants
- `StatusMessage`, `ErrorMessage`, `ActiveTab` (default `"notices"`), and all DTO `List<T>` collections initialize to non-null defaults.

## Side Effects
- None.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
