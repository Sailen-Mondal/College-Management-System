-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists recent staff biometric punch logs optionally filtered by EmployeeCode (FR-ATT-06).

CREATE PROCEDURE [att].[usp_ATT_Biometric_List]
    @EmployeeCode NVARCHAR(32) = NULL,
    @MaxRows      INT          = 100
AS
BEGIN
    SET NOCOUNT ON;

    IF @MaxRows IS NULL OR @MaxRows < 1 SET @MaxRows = 100;
    IF @MaxRows > 500 SET @MaxRows = 500;

    SELECT TOP (@MaxRows)
        b.[PunchLogId],
        b.[FacultyId],
        b.[EmployeeCode],
        f.[FullName] AS [FacultyName],
        b.[DeviceId],
        b.[PunchTimeUtc],
        b.[Direction],
        b.[SourceFormat],
        b.[ImportedAtUtc]
    FROM [att].[BiometricPunchLogs] AS b
    LEFT JOIN [fac].[FacultyProfiles] AS f ON f.[FacultyId] = b.[FacultyId]
    WHERE (@EmployeeCode IS NULL OR b.[EmployeeCode] = @EmployeeCode)
    ORDER BY b.[PunchTimeUtc] DESC, b.[PunchLogId] DESC;
END;
GO
