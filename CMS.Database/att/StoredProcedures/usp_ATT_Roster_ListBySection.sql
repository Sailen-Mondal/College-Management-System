-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists active student roster entries for a section and optional lab batch (FR-ATT-01).

CREATE PROCEDURE [att].[usp_ATT_Roster_ListBySection]
    @AcademicYearId BIGINT,
    @SectionId      BIGINT,
    @LabBatchCode   NVARCHAR(8) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    ;WITH [CombinedRoster] AS
    (
        SELECT
            ISNULL(sr.[RosterId], s.[StudentId]) AS [RosterId],
            s.[StudentId],
            s.[EnrolmentNo],
            s.[FullName] AS [StudentName],
            s.[SectionId],
            s.[AcademicYearId],
            ISNULL(sr.[LabBatchCode], N'ALL') AS [LabBatchCode],
            COALESCE(NULLIF(LTRIM(RTRIM(s.[Email])), N''), sr.[StudentEmail]) AS [StudentEmail],
            COALESCE(NULLIF(LTRIM(RTRIM(s.[GuardianMobile])), N''), NULLIF(LTRIM(RTRIM(s.[Mobile])), N''), sr.[ParentMobile]) AS [ParentMobile]
        FROM [sis].[Students] AS s
        LEFT JOIN [att].[StudentRosters] AS sr
            ON sr.[StudentId] = s.[StudentId]
           AND sr.[SectionId] = s.[SectionId]
           AND sr.[AcademicYearId] = s.[AcademicYearId]
           AND sr.[IsActive] = 1
        WHERE s.[AcademicYearId] = @AcademicYearId
          AND s.[SectionId] = @SectionId
          AND s.[Status] = N'Active'
          AND s.[IsActive] = 1

        UNION ALL

        SELECT
            sr.[RosterId],
            sr.[StudentId],
            sr.[EnrolmentNo],
            sr.[StudentName],
            sr.[SectionId],
            sr.[AcademicYearId],
            sr.[LabBatchCode],
            sr.[StudentEmail],
            sr.[ParentMobile]
        FROM [att].[StudentRosters] AS sr
        WHERE sr.[AcademicYearId] = @AcademicYearId
          AND sr.[SectionId] = @SectionId
          AND sr.[IsActive] = 1
          AND NOT EXISTS (
              SELECT 1
              FROM [sis].[Students] AS s
              WHERE s.[StudentId] = sr.[StudentId]
                AND s.[AcademicYearId] = @AcademicYearId
                AND s.[SectionId] = @SectionId
          )
    )
    SELECT
        [RosterId],
        [StudentId],
        [EnrolmentNo],
        [StudentName],
        [SectionId],
        [AcademicYearId],
        [LabBatchCode],
        [StudentEmail],
        [ParentMobile]
    FROM [CombinedRoster]
    WHERE (
            @LabBatchCode IS NULL
            OR @LabBatchCode = N'ALL'
            OR [LabBatchCode] = N'ALL'
            OR [LabBatchCode] = @LabBatchCode
          )
    ORDER BY [EnrolmentNo] ASC;
END;
GO
