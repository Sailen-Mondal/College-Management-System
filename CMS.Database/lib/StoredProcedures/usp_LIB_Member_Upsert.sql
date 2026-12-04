-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Registers or updates a Library borrower member profile (FR-LIB-02).

CREATE PROCEDURE [lib].[usp_LIB_Member_Upsert]
    @MemberId     BIGINT        = NULL,
    @MemberCode   NVARCHAR(32),
    @MemberType   NVARCHAR(32),
    @StudentId    BIGINT        = NULL,
    @FacultyId    BIGINT        = NULL,
    @UserId       BIGINT        = NULL,
    @FullName     NVARCHAR(150),
    @Email        NVARCHAR(256) = NULL,
    @Mobile       NVARCHAR(20)  = NULL,
    @DepartmentId BIGINT        = NULL,
    @IsBlocked    BIT           = 0,
    @BlockReason  NVARCHAR(250) = NULL,
    @IsActive     BIT           = 1
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @EffectiveId BIGINT = ISNULL(@MemberId, 0);

    IF @EffectiveId > 0
    BEGIN
        UPDATE [lib].[LibraryMembers]
        SET
            [MemberCode]   = @MemberCode,
            [MemberType]   = @MemberType,
            [StudentId]    = @StudentId,
            [FacultyId]    = @FacultyId,
            [UserId]       = @UserId,
            [FullName]     = @FullName,
            [Email]        = @Email,
            [Mobile]       = @Mobile,
            [DepartmentId] = @DepartmentId,
            [IsBlocked]    = @IsBlocked,
            [BlockReason]  = @BlockReason,
            [IsActive]     = @IsActive,
            [UpdatedAtUtc] = SYSUTCDATETIME()
        WHERE [MemberId] = @EffectiveId;
    END
    ELSE
    BEGIN
        SELECT TOP (1) @EffectiveId = [MemberId]
        FROM [lib].[LibraryMembers]
        WHERE [MemberCode] = @MemberCode;

        IF @EffectiveId IS NOT NULL AND @EffectiveId > 0
        BEGIN
            UPDATE [lib].[LibraryMembers]
            SET
                [MemberType]   = @MemberType,
                [StudentId]    = @StudentId,
                [FacultyId]    = @FacultyId,
                [UserId]       = @UserId,
                [FullName]     = @FullName,
                [Email]        = @Email,
                [Mobile]       = @Mobile,
                [DepartmentId] = @DepartmentId,
                [IsBlocked]    = @IsBlocked,
                [BlockReason]  = @BlockReason,
                [IsActive]     = @IsActive,
                [UpdatedAtUtc] = SYSUTCDATETIME()
            WHERE [MemberId] = @EffectiveId;
        END
        ELSE
        BEGIN
            INSERT INTO [lib].[LibraryMembers]
            (
                [MemberCode], [MemberType], [StudentId], [FacultyId], [UserId],
                [FullName], [Email], [Mobile], [DepartmentId], [IsBlocked], [BlockReason], [IsActive]
            )
            VALUES
            (
                @MemberCode, @MemberType, @StudentId, @FacultyId, @UserId,
                @FullName, @Email, @Mobile, @DepartmentId, @IsBlocked, @BlockReason, @IsActive
            );

            SET @EffectiveId = CAST(SCOPE_IDENTITY() AS BIGINT);
        END
    END

    SELECT @EffectiveId AS [MemberId];
END;
GO
