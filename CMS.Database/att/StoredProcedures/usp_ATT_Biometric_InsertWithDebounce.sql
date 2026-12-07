-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Inserts staff biometric punch log while debouncing duplicate punches within 60 seconds (FR-ATT-06).

CREATE PROCEDURE [att].[usp_ATT_Biometric_InsertWithDebounce]
    @EmployeeCode   NVARCHAR(32),
    @DeviceId       NVARCHAR(64),
    @PunchTimeUtc   DATETIME2(3),
    @Direction      NVARCHAR(16) = N'IN',
    @SourceFormat   NVARCHAR(32) = N'CSV',
    @DebounceSeconds INT         = 60
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @DebounceSeconds IS NULL OR @DebounceSeconds < 1 SET @DebounceSeconds = 60;

    DECLARE @FacultyId BIGINT = (
        SELECT TOP (1) [FacultyId]
        FROM [fac].[FacultyProfiles]
        WHERE [EmployeeCode] = @EmployeeCode
    );

    DECLARE @Inserted BIT = 0;

    BEGIN TRAN;

    IF NOT EXISTS
    (
        SELECT 1
        FROM [att].[BiometricPunchLogs] WITH (UPDLOCK, HOLDLOCK)
        WHERE [EmployeeCode] = @EmployeeCode
          AND ABS(DATEDIFF(SECOND, [PunchTimeUtc], @PunchTimeUtc)) <= @DebounceSeconds
    )
    BEGIN
        INSERT INTO [att].[BiometricPunchLogs]
        (
            [FacultyId],
            [EmployeeCode],
            [DeviceId],
            [PunchTimeUtc],
            [Direction],
            [SourceFormat],
            [ImportedAtUtc]
        )
        VALUES
        (
            @FacultyId,
            @EmployeeCode,
            @DeviceId,
            @PunchTimeUtc,
            @Direction,
            @SourceFormat,
            SYSUTCDATETIME()
        );

        SET @Inserted = 1;
    END

    COMMIT TRAN;

    SELECT @Inserted AS [WasInserted];
END;
GO
