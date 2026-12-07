# CMS.Models.Exams

## Overview
Defines dependency-free DTOs, request/result contracts, and string constants for Module 08 Examinations and Results (`FR-EXM-01..08`), covering exam types, exam cycles, date sheets, hall ticket eligibility, mark entry and moderation, course/semester results, and cycle analytics.

## Interface
- `[ExamDtos.cs:ExamConstants]`: Static string arrays `SessionSlots` (`FN`, `AN`) and `ModerationTypes` (`Moderation`, `Revaluation`, `Grace`).
- `[ExamDtos.cs:ExamTypeDto]` and `[ExamDtos.cs:UpsertExamTypeRequest]`: Exam component configuration (`WeightagePercent`, `MaxMarks = 100.00m`, `PassingPercent = 40.00m`).
- `[ExamDtos.cs:ExamCycleDto]` and `[ExamDtos.cs:UpsertExamCycleRequest]`: Academic semester exam cycle and result publication metadata.
- `[ExamDtos.cs:ExamDateSheetItemDto]`, `[ExamDtos.cs:UpsertExamDateSheetRequest]`, and `[ExamDtos.cs:UpsertDateSheetResultDto]`: Exam schedule, room, and invigilator assignment contracts.
- `[ExamDtos.cs:HallTicketDto]` and `[ExamDtos.cs:EvaluateHallTicketRequest]`: Hall ticket eligibility evaluation (attendance, fee clearance, Principal override).
- `[ExamDtos.cs:ExamMarkDto]`, `[ExamDtos.cs:SaveExamMarkRequest]`, `[ExamDtos.cs:LockExamMarksRequest]`, and `[ExamDtos.cs:ModerateMarkRequest]`: Mark capture, locking, absent/UFM flags, and moderation requests.
- `[ExamDtos.cs:StudentCourseResultDto]`, `[ExamDtos.cs:StudentSemesterResultDto]`, and `[ExamDtos.cs:ExamAnalyticsDto]`: Course-level grades, SGPA/CGPA/backlog summaries, and cycle pass/topper analytics.

## Invariants
- None (pure dependency-free POCOs and static constant arrays; no data annotations or runtime validation logic).

## Side Effects
- None.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
