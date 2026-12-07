-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Lists student hostel room allocations with hostel and bed metadata (FR-HST-01).

CREATE PROCEDURE [ht].[usp_HT_HostelAllocation_List]
    @HostelId         BIGINT       = NULL,
    @AcademicYearId   BIGINT       = NULL,
    @StudentId        BIGINT       = NULL,
    @AllocationStatus NVARCHAR(24) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        a.[AllocationId],
        a.[RoomId],
        a.[HostelId],
        h.[HostelCode],
        h.[HostelName],
        r.[BlockName],
        r.[RoomNumber],
        a.[AcademicYearId],
        ay.[YearCode],
        a.[StudentId],
        a.[EnrolmentNo],
        a.[StudentName],
        a.[BedLabel],
        a.[AllocatedFromDate],
        a.[VacatedDate],
        a.[AllocationStatus],
        a.[IsMessOpted],
        h.[MonthlyHostelFeeInr],
        CASE WHEN a.[IsMessOpted] = 1 THEN h.[MonthlyMessFeeInr] ELSE CAST(0.00 AS DECIMAL(10, 2)) END AS [MonthlyMessFeeInr]
    FROM [ht].[HostelAllocations] AS a
    INNER JOIN [ht].[HostelRooms] AS r ON r.[RoomId] = a.[RoomId]
    INNER JOIN [ht].[Hostels] AS h ON h.[HostelId] = a.[HostelId]
    INNER JOIN [mst].[AcademicYears] AS ay ON ay.[AcademicYearId] = a.[AcademicYearId]
    WHERE (@HostelId IS NULL OR a.[HostelId] = @HostelId)
      AND (@AcademicYearId IS NULL OR a.[AcademicYearId] = @AcademicYearId)
      AND (@StudentId IS NULL OR a.[StudentId] = @StudentId)
      AND (@AllocationStatus IS NULL OR a.[AllocationStatus] = @AllocationStatus)
    ORDER BY
        CASE WHEN a.[AllocationStatus] = N'Active' THEN 0 ELSE 1 END ASC,
        h.[HostelCode] ASC,
        r.[RoomNumber] ASC,
        a.[EnrolmentNo] ASC;
END;
GO
