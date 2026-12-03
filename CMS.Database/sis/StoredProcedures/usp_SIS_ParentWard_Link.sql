-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Links a parent portal account to a student ward idempotently (FR-POR-03).

CREATE PROCEDURE [sis].[usp_SIS_ParentWard_Link]
    @ParentUserId BIGINT,
    @StudentId    BIGINT,
    @Relationship NVARCHAR(24) = N'Guardian',
    @IsPrimary    BIT          = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    MERGE INTO [sis].[ParentStudentMap] AS target
    USING (SELECT @ParentUserId AS [ParentUserId], @StudentId AS [StudentId]) AS src
    ON target.[ParentUserId] = src.[ParentUserId] AND target.[StudentId] = src.[StudentId]
    WHEN MATCHED THEN
        UPDATE SET [Relationship] = @Relationship, [IsPrimary] = @IsPrimary
    WHEN NOT MATCHED THEN
        INSERT ([ParentUserId], [StudentId], [Relationship], [IsPrimary])
        VALUES (@ParentUserId, @StudentId, @Relationship, @IsPrimary);

    SELECT TOP (1) [ParentMapId]
    FROM [sis].[ParentStudentMap]
    WHERE [ParentUserId] = @ParentUserId AND [StudentId] = @StudentId;
END;
GO
