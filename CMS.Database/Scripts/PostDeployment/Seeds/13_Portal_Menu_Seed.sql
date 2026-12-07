-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Idempotent seed data for Student/Parent Portal profile requests and sample navigation menu items (FR-POR-01..04).

IF EXISTS (SELECT 1 FROM [sis].[Students] WHERE [StudentId] = 1001)
   AND NOT EXISTS (SELECT 1 FROM [sis].[ProfileUpdateRequests] WHERE [StudentId] = 1001)
BEGIN
    INSERT INTO [sis].[ProfileUpdateRequests] ([StudentId], [RequestedByUserId], [RequestedMobile], [RequestedAddress], [Reason], [Status])
    VALUES (1001, 1, N'+919830021099', N'Salt Lake Sector II Block CD-18, Kolkata', N'Updated alternate mobile number for SMS alerts', N'Pending');
END

PRINT N'[13_Portal_Menu_Seed] Idempotent Portal profile request baseline applied.';
GO
