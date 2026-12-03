-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists submitted admission applications with cycle and merit details (FR-ADM-04..05).

CREATE PROCEDURE [adm].[usp_ADM_Application_List]
    @CycleId        BIGINT        = NULL,
    @ProgramId      BIGINT        = NULL,
    @ScrutinyStatus NVARCHAR(24)  = NULL,
    @Category       NVARCHAR(24)  = NULL,
    @SearchTerm     NVARCHAR(150) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @LikeTerm NVARCHAR(154) = CASE
        WHEN @SearchTerm IS NULL OR LTRIM(RTRIM(@SearchTerm)) = N'' THEN NULL
        ELSE N'%' + LTRIM(RTRIM(@SearchTerm)) + N'%'
    END;

    SELECT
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
    WHERE (@CycleId IS NULL OR a.[CycleId] = @CycleId)
      AND (@ProgramId IS NULL OR a.[ProgramId] = @ProgramId)
      AND (@ScrutinyStatus IS NULL OR a.[ScrutinyStatus] = @ScrutinyStatus)
      AND (@Category IS NULL OR a.[Category] = @Category)
      AND (@LikeTerm IS NULL OR a.[ApplicationNo] LIKE @LikeTerm OR a.[FullName] LIKE @LikeTerm OR a.[Email] LIKE @LikeTerm)
    ORDER BY
        CASE WHEN a.[MeritRank] IS NULL THEN 1 ELSE 0 END ASC,
        a.[MeritRank] ASC,
        a.[MeritIndexScore] DESC,
        a.[SubmittedAtUtc] DESC;
END;
GO
