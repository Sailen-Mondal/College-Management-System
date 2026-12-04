-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Table-valued parameter type for atomic batch student attendance capture per period (FR-ATT-01).

CREATE TYPE [att].[AttendanceRecordTableType] AS TABLE
(
    [StudentId]   BIGINT        NOT NULL,
    [EnrolmentNo] NVARCHAR(32)  NOT NULL,
    [StudentName] NVARCHAR(150) NOT NULL,
    [Status]      NCHAR(1)      NOT NULL,
    [Remarks]     NVARCHAR(200) NULL
);
GO
