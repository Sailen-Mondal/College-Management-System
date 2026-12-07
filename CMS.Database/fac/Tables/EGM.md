# CMS.Database/fac/Tables

## Overview
Defines the relational tables for the faculty management (`fac`) schema, storing faculty profiles, subject-to-faculty allocations, leave types, annual leave balances, leave requests, and anonymous student feedback.

## Interface
- `[FacultyProfiles.sql:fac.FacultyProfiles]`: Faculty employee directory (`FacultyId` PK, `UserId` filtered UQ, `DepartmentId`, `EmployeeCode` UQ, `Email` UQ, `FullName`, `Designation`, `EmploymentType`, `MaxWeeklyHours`, `IsHod`, `EmploymentStatus`; index `IX_fac_FacultyProfiles_DepartmentStatus`).
- `[SubjectAllocations.sql:fac.SubjectAllocations]`: Course/section teaching assignments (`SubjectAllocationId` PK, `FacultyId`, `CourseId`, `SectionId`, `AcademicYearId`, `SemesterId`, `SemesterNumber`, `RoleType`, `WeeklyHours`, `IsActive`; indexes `IX_fac_SubjectAllocations_YearFaculty`, filtered `IX_fac_SubjectAllocations_SectionCourse`).
- `[LeaveTypes.sql:fac.LeaveTypes]`: Configurable leave categories (`LeaveTypeId` PK, `LeaveCode` UQ, `LeaveName`, `DefaultAnnualQuota`, `IsPaid`, `AllowCarryForward`, `MaxConsecutiveDays`, `RequiresDocument`, `IsActive`).
- `[LeaveBalances.sql:fac.LeaveBalances]`: Per-faculty annual leave balances (`LeaveBalanceId` PK, `FacultyId`, `AcademicYearId`, `LeaveTypeId`, `AllocatedDays`, `CarriedForwardDays`, `UsedDays`, `PendingDays`).
- `[FacultyLeaveRequests.sql:fac.FacultyLeaveRequests]`: Faculty leave applications and review audit (`LeaveRequestId` PK, `FacultyId`, `AcademicYearId`, `LeaveTypeId`, `FromDate`, `ToDate`, `TotalDays`, `IsHalfDay`, `SubstituteFacultyId`, `Status`, `ReviewedByUserId`, `ReviewedByRole`; indexes `IX_fac_FacultyLeaveRequests_FacultyStatus`, `IX_fac_FacultyLeaveRequests_YearDates`).
- `[FacultyFeedback.sql:fac.FacultyFeedback]`: Anonymous student feedback ratings and comments (`FeedbackId` PK, `FacultyId`, `CourseId`, `SectionId`, `AcademicYearId`, `SemesterNumber`, `SubmissionHash`, 4 rating columns, `OverallRating`, `Comments`; index `IX_fac_FacultyFeedback_FacultyYear`).

## Invariants
- `fac.FacultyProfiles` enforces `UX_fac_FacultyProfiles_UserId` (`WHERE UserId IS NOT NULL`), unique `EmployeeCode` and `Email`, `EmploymentType IN ('Permanent','Contract','Visiting','Guest')`, `EmploymentStatus IN ('Active','OnLeave','Sabbatical','Resigned','Retired','Suspended')`, `ExperienceYears` `[0,70]`, and `MaxWeeklyHours` `[0,60]`.
- `fac.SubjectAllocations` enforces UQ `(FacultyId, CourseId, SectionId, AcademicYearId, SemesterNumber)`, `RoleType IN ('Primary','CoFaculty','LabAssistant')`, and `WeeklyHours > 0 AND <= 40`.
- `fac.LeaveBalances` enforces UQ `(FacultyId, AcademicYearId, LeaveTypeId)`, non-negative day columns, and `(UsedDays + PendingDays) <= (AllocatedDays + CarriedForwardDays)`.
- `fac.FacultyLeaveRequests` enforces `ToDate >= FromDate`, `TotalDays > 0 AND <= 366`, and `Status IN ('Pending','HodApproved','Approved','Rejected','Cancelled')`.
- `fac.FacultyFeedback` enforces UQ `(FacultyId, CourseId, AcademicYearId, SemesterNumber, SubmissionHash)` for anonymous deduplication and ratings `1..5`.

## Side Effects
- Static DDL definitions creating 6 `[fac]` schema tables, foreign keys, unique/check/default constraints, and indexes; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
