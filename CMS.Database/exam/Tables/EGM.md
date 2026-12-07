# CMS.Database/exam/Tables

## Overview
Defines the relational tables for the examination (`exam`) schema, covering assessment types and weightages, semester exam cycles, clash-free date sheets, 3-tier hall ticket eligibility tracking, assessment marks with lock and UFM flags, immutable mark moderation logs, and course/semester CBCS results.

## Interface
- `[ExamTypes.sql:exam.ExamTypes]`: Assessment type definitions and passing/weightage rules (`ExamTypeId` PK, `TypeCode` UQ, `TypeName`, `WeightagePercent`, `MaxMarks`, `PassingPercent`, `IsActive`).
- `[ExamCycles.sql:exam.ExamCycles]`: Semester exam cycles (`ExamCycleId` PK, `CycleCode` UQ, `CycleName`, `AcademicYearId`, `SemesterNumber`, `RegulationId`, `StartDate`, `EndDate`, `ResultsPublished`, `PublishedAtUtc`, `IsActive`).
- `[ExamDateSheets.sql:exam.ExamDateSheets]`: Scheduled exam date sheet slots (`DateSheetId` PK, `ExamCycleId`, `ExamTypeId`, `CourseId`, `ExamDate`, `SessionSlot`, `RoomId`, `InvigilatorFacultyId`).
- `[HallTickets.sql:exam.HallTickets]`: Hall tickets and 3-tier attendance/fee eligibility evaluation (`HallTicketId` PK, `ExamCycleId`, `StudentId`, `EnrolmentNo`, `StudentName`, `HallTicketNo`, `AttendancePercent`, `AttendanceStatus`, `IsFeeCleared`, `IsPrincipalOverride`, `OverrideReason`, `EligibilityStatus`, `IssuedAtUtc`).
- `[ExamMarks.sql:exam.ExamMarks]`: Student assessment marks (`MarkId` PK, `ExamCycleId`, `ExamTypeId`, `CourseId`, `StudentId`, `MaxMarks`, `MarksObtained`, `IsAbsent`, `IsUfmHold`, `IsLocked`, `SubmittedByFacultyId`, `UpdatedAtUtc`).
- `[MarkModerations.sql:exam.MarkModerations]`: Immutable audit log for mark moderations, revaluations, and grace marks (`ModerationId` PK, `MarkId`, `PreviousMarks`, `RevisedMarks`, `ModerationType`, `Reason`, `ApprovedByUserId`, `CreatedAtUtc`).
- `[StudentResults.sql:exam.StudentCourseResults]`: Processed course-level CBCS grades (`CourseResultId` PK, `ExamCycleId`, `StudentId`, `CourseId`, `CourseCode`, `Credits`, `TotalWeightedMarks`, `GradeLetter`, `GradePoint`, `IsPass`, `IsBacklog`, `IsUfmHold`).
- `[StudentResults.sql:exam.StudentSemesterResults]`: Processed semester CBCS SGPA/CGPA results (`SemesterResultId` PK, `ExamCycleId`, `AcademicYearId`, `SemesterNumber`, `StudentId`, `TotalCreditsRegistered`, `TotalCreditsEarned`, `Sgpa`, `Cgpa`, `BacklogCount`, `ResultStatus`, `IsPublished`, `PublishedAtUtc`).

## Invariants
- Enforces `UQ_exam_ExamTypes_Code`, `UQ_exam_ExamCycles_Code`, `UQ_exam_DateSheet_Course` on `(ExamCycleId, ExamTypeId, CourseId)`, `UQ_exam_HallTickets_CycleStudent` on `(ExamCycleId, StudentId)`, `UQ_exam_ExamMarks_Key` on `(ExamCycleId, ExamTypeId, CourseId, StudentId)`, `UQ_exam_CourseResults_Key` on `(ExamCycleId, StudentId, CourseId)`, and `UQ_exam_SemResults_Key` on `(ExamCycleId, StudentId)`.
- Enforces `CK_exam_DateSheet_Slot` (`FN`, `AN`), `CK_exam_Marks_Bounds` (`0 <= MarksObtained <= MaxMarks`), `CK_exam_HallTickets_Status` (`Issued`, `BlockedAttendance`, `BlockedFees`, `BlockedBoth`), `CK_exam_Moderations_Type` (`Moderation`, `Revaluation`, `Grace`), and `CK_exam_SemResults_Status` (`Pass`, `Backlog`, `Withheld`).
- Foreign keys link to `mst.AcademicYears`, `mst.Regulations`, `mst.Courses`, `tt.Rooms`, `fac.FacultyProfiles`, and `sis.Students`.

## Side Effects
- Static DDL definitions creating 8 tables, primary/unique/foreign-key/check/default constraints in the `[exam]` schema; no runtime data mutations.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
