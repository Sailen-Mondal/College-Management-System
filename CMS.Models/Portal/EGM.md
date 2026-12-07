# CMS.Models.Portal

## Overview
Defines dependency-free DTO contracts for Module 13 Student and Parent Portal, covering student/parent profile correction requests and an aggregated dashboard view model composing records from Attendance, Communication, Exams, Fees, Library, Students, and Timetable.

## Interface
- `[PortalDtos.cs:ProfileUpdateRequestDto]`: Read contract for student contact/address update requests (`RequestId`, `StudentId`, `RequestedMobile`, `RequestedEmail`, `RequestedAddress`, `Reason`, `Status = "Pending"`, reviewer metadata).
- `[PortalDtos.cs:SubmitProfileUpdateRequest]`: Submission contract (`StudentId`, `RequestedMobile`, `RequestedEmail`, `RequestedAddress`, `Reason`).
- `[PortalDtos.cs:ReviewProfileUpdateRequest]`: Review contract (`Status = "Approved"`, `ReviewerRemarks`).
- `[PortalDtos.cs:StudentPortalDashboardDto]`: Composite dashboard payload holding `Student` (`StudentProfileDto`), `LinkedWards` (`List<ParentWardDto>`), `TodayTimetable` (`List<TimetableEntryDto>`), `AttendanceSummary` (`List<ExamAttendanceEligibilityDto>`), `PublishedResults` (`List<StudentSemesterResultDto>`), `FeeDemands` (`List<StudentFeeDemandDto>`), `FeePayments` (`List<FeePaymentDto>`), `HallTickets` (`List<HallTicketDto>`), `ActiveLibraryLoans` (`List<BookLoanDto>`), `RecentNotices` (`List<NoticeDto>`), and `ProfileUpdateRequests` (`List<ProfileUpdateRequestDto>`).

## Invariants
- None (pure dependency-free POCOs composing sibling DTO types from `CMS.Models.Attendance`, `CMS.Models.Communication`, `CMS.Models.Exams`, `CMS.Models.Fees`, `CMS.Models.Library`, `CMS.Models.Students`, and `CMS.Models.Timetable`).

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
