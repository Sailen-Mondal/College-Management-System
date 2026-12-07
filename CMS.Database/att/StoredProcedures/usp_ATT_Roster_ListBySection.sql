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
    FROM [att].[StudentRosters]
    WHERE [AcademicYearId] = @AcademicYearId
      AND [SectionId] = @SectionId
      AND [IsActive] = 1
      AND (
            @LabBatchCode IS NULL
            OR @LabBatchCode = N'ALL'
            OR [LabBatchCode] = N'ALL'
            OR [LabBatchCode] = @LabBatchCode
          )
    ORDER BY [EnrolmentNo] ASC;
END;
GO
