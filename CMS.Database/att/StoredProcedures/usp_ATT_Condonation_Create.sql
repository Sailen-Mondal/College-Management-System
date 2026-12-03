-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Creates an attendance condonation request for 65%-74.99% shortage cases (FR-ATT-05).

CREATE PROCEDURE [att].[usp_ATT_Condonation_Create]
    @AcademicYearId BIGINT,
    @SemesterNumber INT,
    @StudentId      BIGINT,
    @EnrolmentNo    NVARCHAR(32),
    @StudentName    NVARCHAR(150),
    @CourseId       BIGINT        = NULL,
    @CurrentPercent DECIMAL(5, 2),
    @Reason         NVARCHAR(400)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    INSERT INTO [att].[CondonationRequests]
    (
        [AcademicYearId],
        [SemesterNumber],
        [StudentId],
        [EnrolmentNo],
        [StudentName],
        [CourseId],
        [CurrentPercent],
        [Reason],
        [Status],
        [CreatedAtUtc]
    )
    VALUES
    (
        @AcademicYearId,
        @SemesterNumber,
        @StudentId,
        @EnrolmentNo,
        @StudentName,
        @CourseId,
        @CurrentPercent,
        @Reason,
        N'Pending',
        SYSUTCDATETIME()
    );

    SELECT CAST(SCOPE_IDENTITY() AS BIGINT) AS [CondonationRequestId];
END;
GO
