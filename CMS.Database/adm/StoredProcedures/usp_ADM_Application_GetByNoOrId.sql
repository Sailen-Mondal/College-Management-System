-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Retrieves an application by ApplicationId or by ApplicationNo + Mobile for public applicant tracking (FR-ADM-07).

CREATE PROCEDURE [adm].[usp_ADM_Application_GetByNoOrId]
    @ApplicationId BIGINT       = NULL,
    @ApplicationNo NVARCHAR(32) = NULL,
    @Mobile        NVARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT TOP (1)
        a.[ApplicationId],
        a.[ApplicationNo],
        a.[CycleId],
        c.[CycleCode],
        a.[ProgramId],
        p.[ProgramCode],
        p.[ProgramName],
        a.[AcademicYearId],
        a.[FullName],
        a.[DateOfBirth],
        a.[Gender],
        a.[Category],
        a.[IsPwD],
        a.[Email],
        a.[Mobile],
        a.[GuardianName],
        a.[GuardianMobile],
        a.[AddressLine],
        a.[City],
        a.[State],
        a.[TwelfthPercent],
        a.[EntranceScore],
        a.[MeritIndexScore],
        a.[PaymentStatus],
        a.[PaymentReference],
        a.[FeePaidAtUtc],
        a.[ScrutinyStatus],
        a.[AllocatedCategory],
        a.[MeritRank],
        a.[EnrolledStudentId],
        a.[EnrolmentNo],
        a.[RejectionReason],
        a.[SubmittedAtUtc]
    FROM [adm].[Applications] AS a
    INNER JOIN [adm].[AdmissionCycles] AS c ON c.[CycleId] = a.[CycleId]
    INNER JOIN [mst].[Programs] AS p ON p.[ProgramId] = a.[ProgramId]
    WHERE (@ApplicationId IS NOT NULL AND a.[ApplicationId] = @ApplicationId)
       OR (@ApplicationId IS NULL AND @ApplicationNo IS NOT NULL AND a.[ApplicationNo] = @ApplicationNo AND (@Mobile IS NULL OR a.[Mobile] = @Mobile));
END;
GO
