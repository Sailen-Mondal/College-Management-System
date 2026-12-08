-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-03
-- Purpose: Idempotent MERGE seed data for Reports, Audit Log Viewer, MIS/NAAC, and DPDP consent baseline (FR-RPT-01..04, NFR-05).

DECLARE @ReportsParentId INT = (
    SELECT TOP (1) [MenuItemId]
    FROM [auth].[MenuItems]
    WHERE [ParentMenuItemId] IS NULL
      AND [ModuleCode] = N'RPT'
);

IF @ReportsParentId IS NOT NULL
BEGIN
    MERGE INTO [auth].[MenuItems] AS target
    USING (VALUES
        (@ReportsParentId, N'RPT', N'Audit Log Viewer',    N'shield-check', N'Reports', N'Home', N'Index', N'/Reports',     N'RPT.AUDIT.VIEW', 141),
        (@ReportsParentId, N'RPT', N'MIS, NAAC and DPDP',  N'bar-chart-2',  N'Reports', N'Mis',  N'Index', N'/Reports/Mis', N'RPT.AUDIT.VIEW', 142)
    ) AS src ([ParentMenuItemId], [ModuleCode], [Title], [IconSvgKey], [AreaName], [ControllerName], [ActionName], [RouteUrl], [RequiredPermissionCode], [DisplayOrder])
    ON target.[ParentMenuItemId] = src.[ParentMenuItemId]
       AND target.[ModuleCode] = src.[ModuleCode]
       AND target.[Title] = src.[Title]
    WHEN MATCHED THEN
        UPDATE SET
            target.[IconSvgKey]             = src.[IconSvgKey],
            target.[AreaName]               = src.[AreaName],
            target.[ControllerName]         = src.[ControllerName],
            target.[ActionName]             = src.[ActionName],
            target.[RouteUrl]               = src.[RouteUrl],
            target.[RequiredPermissionCode] = src.[RequiredPermissionCode],
            target.[DisplayOrder]           = src.[DisplayOrder],
            target.[IsActive]               = 1
    WHEN NOT MATCHED THEN
        INSERT ([ParentMenuItemId], [ModuleCode], [Title], [IconSvgKey], [AreaName], [ControllerName], [ActionName], [RouteUrl], [RequiredPermissionCode], [DisplayOrder], [IsActive])
        VALUES (src.[ParentMenuItemId], src.[ModuleCode], src.[Title], src.[IconSvgKey], src.[AreaName], src.[ControllerName], src.[ActionName], src.[RouteUrl], src.[RequiredPermissionCode], src.[DisplayOrder], 1);
END;

IF NOT EXISTS (SELECT 1 FROM [audit].[DpdpConsentRecords] WHERE [StudentId] = 1001 AND [ConsentScope] = N'AcademicAndExamProcessing')
BEGIN
    INSERT INTO [audit].[DpdpConsentRecords] ([StudentId], [SubjectName], [ConsentScope], [IsGranted], [IsAdultSelfConsent], [GuardianName])
    VALUES (1001, N'Rahul Sharma', N'AcademicAndExamProcessing', 1, 1, NULL);
END

IF NOT EXISTS (SELECT 1 FROM [audit].[AuditLog])
BEGIN
    INSERT INTO [audit].[AuditLog] ([ModuleCode], [EntityName], [EntityId], [Action], [UserName], [UserRole], [NewValuesJson], [IpAddress], [CorrelationId])
    VALUES (N'RPT', N'audit.AuditLog', N'1', N'SEED_INIT', N'system.seed', N'SUPER_ADMIN', N'{"status":"baseline_initialized"}', N'127.0.0.1', N'seed-init-0001');
END

PRINT N'[14_ReportsAudit_Menu_Seed] Idempotent Reports, MIS/NAAC, and DPDP baseline applied.';
GO
