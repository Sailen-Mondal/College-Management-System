-- Author: Sailen Mondal
-- Date: 2026-12-02
-- Purpose: Idempotent MERGE seed data for 11 RBAC roles, 14-module permissions, role permissions, 14 navigation menus, and non-prod Indian demo accounts (FR-AUTH-01..08).

-- 1. Seed 11 canonical RBAC roles (2FA enforced on SUPER_ADMIN, ACCOUNTANT, EXAM_CONTROLLER).
MERGE INTO [auth].[Roles] AS target
USING (VALUES
    (N'SUPER_ADMIN',     N'Super Admin',               N'Full system configuration, user and role management, master data, audit logs.', CAST(1 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
    (N'PRINCIPAL',       N'Principal / Management',    N'Institution-wide read-only dashboards and statutory approvals (concessions, leave).', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
    (N'REGISTRAR',       N'Registrar / Admin Staff',   N'Admissions, student records, certificates, user provisioning, notices, and audit review.', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
    (N'HOD',             N'Head of Department',        N'Department timetable, faculty subject allocation, attendance and marks approvals.', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
    (N'FACULTY',         N'Faculty',                   N'Own timetable, period attendance capture, marks entry, class lists, and leave.', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
    (N'EXAM_CONTROLLER', N'Exam Controller',           N'Exam schedules, hall tickets, moderation, result processing, and publication.', CAST(1 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
    (N'ACCOUNTANT',      N'Accountant',                N'Fee structures, demands, online/counter collections, refunds, and Tally export.', CAST(1 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
    (N'LIBRARIAN',       N'Librarian',                 N'Book catalogue, issue/return/renew workflow, reservations, and overdue fines.', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
    (N'WARDEN',          N'Hostel / Transport Warden', N'Hostel room/bed and transport route/stop allocation with fee linkage.', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
    (N'STUDENT',         N'Student',                   N'Self-service profile, timetable, attendance, results, fee payment, library, and notices.', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT)),
    (N'PARENT',          N'Parent / Guardian',         N'Read-only access to mapped ward attendance, results, fee payment, and notices.', CAST(0 AS BIT), CAST(1 AS BIT), CAST(1 AS BIT))
) AS src ([RoleCode], [RoleName], [Description], [RequiresTwoFactor], [IsSystemRole], [IsActive])
ON target.[RoleCode] = src.[RoleCode]
WHEN MATCHED THEN
    UPDATE SET
        target.[RoleName]          = src.[RoleName],
        target.[Description]       = src.[Description],
        target.[RequiresTwoFactor] = src.[RequiresTwoFactor],
        target.[IsSystemRole]      = src.[IsSystemRole],
        target.[IsActive]          = src.[IsActive]
WHEN NOT MATCHED THEN
    INSERT ([RoleCode], [RoleName], [Description], [RequiresTwoFactor], [IsSystemRole], [IsActive])
    VALUES (src.[RoleCode], src.[RoleName], src.[Description], src.[RequiresTwoFactor], src.[IsSystemRole], src.[IsActive]);

-- 2. Seed core permissions across all 14 ERP modules.
MERGE INTO [auth].[Permissions] AS target
USING (VALUES
    (N'AUTH.USERS.VIEW',    N'AUTH', N'View user accounts, session lists, and login history.'),
    (N'AUTH.USERS.MANAGE',  N'AUTH', N'Create/edit user accounts, assign roles, unlock accounts, and reset passwords.'),
    (N'AUTH.ROLES.VIEW',    N'AUTH', N'View RBAC roles and assigned permission matrix.'),
    (N'MST.VIEW',           N'MST',  N'View institution profile, academic years, departments, programs, courses, and holidays.'),
    (N'MST.MANAGE',         N'MST',  N'Create, update, and bulk import academic master data.'),
    (N'ADM.VIEW',           N'ADM',  N'View admissions applications, merit lists, and analytics.'),
    (N'ADM.MANAGE',         N'ADM',  N'Verify, shortlist, admit, or reject admission applications.'),
    (N'SIS.VIEW',           N'SIS',  N'Search students and view Student 360 records.'),
    (N'SIS.MANAGE',         N'SIS',  N'Manage student profiles, semester promotions, and certificates.'),
    (N'FAC.VIEW',           N'FAC',  N'View faculty profiles, allocations, and workload.'),
    (N'FAC.MANAGE',         N'FAC',  N'Manage faculty records, subject allocations, and leave approvals.'),
    (N'TT.VIEW',            N'TT',   N'View class, faculty, and room timetables.'),
    (N'TT.MANAGE',          N'TT',   N'Manage period slots, timetables, and substitute arrangements.'),
    (N'ATT.VIEW',           N'ATT',  N'View attendance registers and shortage lists.'),
    (N'ATT.MARK',           N'ATT',  N'Capture subject-wise period attendance.'),
    (N'ATT.OVERRIDE',       N'ATT',  N'Approve late attendance edits and condonation requests.'),
    (N'EXAM.VIEW',          N'EXAM', N'View exam schedules, hall tickets, and published results.'),
    (N'EXAM.MARKS.ENTER',   N'EXAM', N'Enter and submit course assessment marks.'),
    (N'EXAM.MANAGE',        N'EXAM', N'Manage exam cycles, moderation, and result publication.'),
    (N'FEE.VIEW',           N'FEE',  N'View fee structures, demands, receipts, and defaulters.'),
    (N'FEE.COLLECT',        N'FEE',  N'Manage fee structures, demands, collections, refunds, and Tally exports.'),
    (N'LIB.VIEW',           N'LIB',  N'Search library OPAC catalogue and view borrowing status.'),
    (N'LIB.MANAGE',         N'LIB',  N'Catalogue books and process issues, returns, and overdue fines.'),
    (N'HT.VIEW',            N'HT',   N'View hostel rooms and transport route assignments.'),
    (N'HT.MANAGE',          N'HT',   N'Manage hostel/transport allocations and linked charges.'),
    (N'COMM.VIEW',          N'COMM', N'View targeted notices, events, and notifications.'),
    (N'COMM.MANAGE',        N'COMM', N'Publish circulars, manage events, and configure notification templates.'),
    (N'POR.STUDENT.VIEW',   N'POR',  N'Access Student Self-Service Portal.'),
    (N'POR.PARENT.VIEW',    N'POR',  N'Access Parent / Guardian Ward Portal.'),
    (N'RPT.DASHBOARD.VIEW', N'RPT',  N'View role-based KPI dashboards and standard MIS reports.'),
    (N'RPT.AUDIT.VIEW',     N'RPT',  N'View statutory entity audit logs and change diffs.'),
    (N'RPT.DPDP.MANAGE',    N'RPT',  N'Manage DPDP consent records and data erasure workflows.')
) AS src ([PermissionCode], [ModuleCode], [Description])
ON target.[PermissionCode] = src.[PermissionCode]
WHEN MATCHED THEN
    UPDATE SET
        target.[ModuleCode]  = src.[ModuleCode],
        target.[Description] = src.[Description],
        target.[IsActive]    = 1
WHEN NOT MATCHED THEN
    INSERT ([PermissionCode], [ModuleCode], [Description], [IsActive])
    VALUES (src.[PermissionCode], src.[ModuleCode], src.[Description], 1);

-- 3. Assign all active permissions to SUPER_ADMIN and module-scoped permissions to all other 10 roles.
MERGE INTO [auth].[RolePermissions] AS target
USING (
    SELECT r.[RoleId], p.[PermissionId]
    FROM [auth].[Roles] AS r
    CROSS JOIN [auth].[Permissions] AS p
    WHERE r.[RoleCode] = N'SUPER_ADMIN'
      AND p.[IsActive] = 1
) AS src
ON target.[RoleId] = src.[RoleId] AND target.[PermissionId] = src.[PermissionId]
WHEN NOT MATCHED THEN
    INSERT ([RoleId], [PermissionId])
    VALUES (src.[RoleId], src.[PermissionId]);

MERGE INTO [auth].[RolePermissions] AS target
USING (
    SELECT r.[RoleId], p.[PermissionId]
    FROM (VALUES
        (N'PRINCIPAL', N'AUTH.USERS.VIEW'),
        (N'PRINCIPAL', N'AUTH.ROLES.VIEW'),
        (N'PRINCIPAL', N'MST.VIEW'),
        (N'PRINCIPAL', N'ADM.VIEW'),
        (N'PRINCIPAL', N'SIS.VIEW'),
        (N'PRINCIPAL', N'FAC.VIEW'),
        (N'PRINCIPAL', N'FAC.MANAGE'),
        (N'PRINCIPAL', N'TT.VIEW'),
        (N'PRINCIPAL', N'ATT.VIEW'),
        (N'PRINCIPAL', N'ATT.OVERRIDE'),
        (N'PRINCIPAL', N'EXAM.VIEW'),
        (N'PRINCIPAL', N'FEE.VIEW'),
        (N'PRINCIPAL', N'LIB.VIEW'),
        (N'PRINCIPAL', N'HT.VIEW'),
        (N'PRINCIPAL', N'COMM.VIEW'),
        (N'PRINCIPAL', N'RPT.DASHBOARD.VIEW'),
        (N'PRINCIPAL', N'RPT.AUDIT.VIEW'),

        (N'REGISTRAR', N'AUTH.USERS.VIEW'),
        (N'REGISTRAR', N'AUTH.USERS.MANAGE'),
        (N'REGISTRAR', N'AUTH.ROLES.VIEW'),
        (N'REGISTRAR', N'MST.VIEW'),
        (N'REGISTRAR', N'MST.MANAGE'),
        (N'REGISTRAR', N'ADM.VIEW'),
        (N'REGISTRAR', N'ADM.MANAGE'),
        (N'REGISTRAR', N'SIS.VIEW'),
        (N'REGISTRAR', N'SIS.MANAGE'),
        (N'REGISTRAR', N'FAC.VIEW'),
        (N'REGISTRAR', N'TT.VIEW'),
        (N'REGISTRAR', N'ATT.VIEW'),
        (N'REGISTRAR', N'EXAM.VIEW'),
        (N'REGISTRAR', N'FEE.VIEW'),
        (N'REGISTRAR', N'COMM.VIEW'),
        (N'REGISTRAR', N'COMM.MANAGE'),
        (N'REGISTRAR', N'RPT.DASHBOARD.VIEW'),
        (N'REGISTRAR', N'RPT.AUDIT.VIEW'),
        (N'REGISTRAR', N'RPT.DPDP.MANAGE'),

        (N'HOD', N'MST.VIEW'),
        (N'HOD', N'SIS.VIEW'),
        (N'HOD', N'FAC.VIEW'),
        (N'HOD', N'FAC.MANAGE'),
        (N'HOD', N'TT.VIEW'),
        (N'HOD', N'TT.MANAGE'),
        (N'HOD', N'ATT.VIEW'),
        (N'HOD', N'ATT.MARK'),
        (N'HOD', N'ATT.OVERRIDE'),
        (N'HOD', N'EXAM.VIEW'),
        (N'HOD', N'EXAM.MARKS.ENTER'),
        (N'HOD', N'COMM.VIEW'),
        (N'HOD', N'COMM.MANAGE'),
        (N'HOD', N'RPT.DASHBOARD.VIEW'),

        (N'FACULTY', N'SIS.VIEW'),
        (N'FACULTY', N'FAC.VIEW'),
        (N'FACULTY', N'TT.VIEW'),
        (N'FACULTY', N'ATT.VIEW'),
        (N'FACULTY', N'ATT.MARK'),
        (N'FACULTY', N'EXAM.VIEW'),
        (N'FACULTY', N'EXAM.MARKS.ENTER'),
        (N'FACULTY', N'LIB.VIEW'),
        (N'FACULTY', N'COMM.VIEW'),

        (N'EXAM_CONTROLLER', N'MST.VIEW'),
        (N'EXAM_CONTROLLER', N'SIS.VIEW'),
        (N'EXAM_CONTROLLER', N'TT.VIEW'),
        (N'EXAM_CONTROLLER', N'ATT.VIEW'),
        (N'EXAM_CONTROLLER', N'EXAM.VIEW'),
        (N'EXAM_CONTROLLER', N'EXAM.MARKS.ENTER'),
        (N'EXAM_CONTROLLER', N'EXAM.MANAGE'),
        (N'EXAM_CONTROLLER', N'COMM.VIEW'),
        (N'EXAM_CONTROLLER', N'RPT.DASHBOARD.VIEW'),

        (N'ACCOUNTANT', N'MST.VIEW'),
        (N'ACCOUNTANT', N'ADM.VIEW'),
        (N'ACCOUNTANT', N'SIS.VIEW'),
        (N'ACCOUNTANT', N'FEE.VIEW'),
        (N'ACCOUNTANT', N'FEE.COLLECT'),
        (N'ACCOUNTANT', N'LIB.VIEW'),
        (N'ACCOUNTANT', N'HT.VIEW'),
        (N'ACCOUNTANT', N'COMM.VIEW'),
        (N'ACCOUNTANT', N'RPT.DASHBOARD.VIEW'),

        (N'LIBRARIAN', N'SIS.VIEW'),
        (N'LIBRARIAN', N'LIB.VIEW'),
        (N'LIBRARIAN', N'LIB.MANAGE'),
        (N'LIBRARIAN', N'COMM.VIEW'),

        (N'WARDEN', N'SIS.VIEW'),
        (N'WARDEN', N'HT.VIEW'),
        (N'WARDEN', N'HT.MANAGE'),
        (N'WARDEN', N'COMM.VIEW'),

        (N'STUDENT', N'POR.STUDENT.VIEW'),
        (N'STUDENT', N'FAC.VIEW'),
        (N'STUDENT', N'TT.VIEW'),
        (N'STUDENT', N'ATT.VIEW'),
        (N'STUDENT', N'EXAM.VIEW'),
        (N'STUDENT', N'FEE.VIEW'),
        (N'STUDENT', N'LIB.VIEW'),
        (N'STUDENT', N'COMM.VIEW'),

        (N'PARENT', N'POR.STUDENT.VIEW'),
        (N'PARENT', N'POR.PARENT.VIEW'),
        (N'PARENT', N'COMM.VIEW')
    ) AS map ([RoleCode], [PermissionCode])
    INNER JOIN [auth].[Roles] AS r ON r.[RoleCode] = map.[RoleCode]
    INNER JOIN [auth].[Permissions] AS p ON p.[PermissionCode] = map.[PermissionCode]
) AS src
ON target.[RoleId] = src.[RoleId] AND target.[PermissionId] = src.[PermissionId]
WHEN NOT MATCHED THEN
    INSERT ([RoleId], [PermissionId])
    VALUES (src.[RoleId], src.[PermissionId]);

-- 4. Seed all 14 top-level DB-driven sidebar menu items.
MERGE INTO [auth].[MenuItems] AS target
USING (VALUES
    (N'AUTH', N'Auth and RBAC',        N'shield-lock',  N'Auth',            N'Home', N'Index', N'/Auth',            N'AUTH.USERS.VIEW',  10),
    (N'MST',  N'Master Data',          N'database',     N'MasterData',      N'Home', N'Index', N'/MasterData',      N'MST.VIEW',         20),
    (N'ADM',  N'Admissions',           N'file-plus',    N'Admissions',      N'Home', N'Index', N'/Admissions',      N'ADM.VIEW',         30),
    (N'SIS',  N'Students (SIS)',       N'users',        N'Students',        N'Home', N'Index', N'/Students',        N'SIS.VIEW',         40),
    (N'FAC',  N'Faculty and Staff',    N'briefcase',    N'Faculty',         N'Home', N'Index', N'/Faculty',         N'FAC.VIEW',         50),
    (N'TT',   N'Timetable',            N'calendar',     N'Timetable',       N'Home', N'Index', N'/Timetable',       N'TT.VIEW',          60),
    (N'ATT',  N'Attendance',           N'check-square', N'Attendance',      N'Home', N'Index', N'/Attendance',      N'ATT.VIEW',         70),
    (N'EXAM', N'Exams and Results',    N'award',        N'Exams',           N'Home', N'Index', N'/Exams',           N'EXAM.VIEW',        80),
    (N'FEE',  N'Fees and Finance',     N'credit-card',  N'Fees',            N'Home', N'Index', N'/Fees',            N'FEE.VIEW',         90),
    (N'LIB',  N'Library',              N'book-open',    N'Library',         N'Home', N'Index', N'/Library',         N'LIB.VIEW',         100),
    (N'HT',   N'Hostel and Transport', N'home',         N'HostelTransport', N'Home', N'Index', N'/HostelTransport', N'HT.VIEW',          110),
    (N'COMM', N'Communication',        N'bell',         N'Communication',   N'Home', N'Index', N'/Communication',   N'COMM.VIEW',        120),
    (N'POR',  N'Student Portal',       N'user-check',   N'Portal',          N'Home', N'Index', N'/Portal',          N'POR.STUDENT.VIEW', 130),
    (N'RPT',  N'Reports and Audit',    N'bar-chart',    N'Reports',         N'Home', N'Index', N'/Reports',         N'RPT.AUDIT.VIEW',   140)
) AS src ([ModuleCode], [Title], [IconSvgKey], [AreaName], [ControllerName], [ActionName], [RouteUrl], [RequiredPermissionCode], [DisplayOrder])
ON target.[ParentMenuItemId] IS NULL
   AND target.[ModuleCode] = src.[ModuleCode]
WHEN MATCHED THEN
    UPDATE SET
        target.[Title]                  = src.[Title],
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
    VALUES (NULL, src.[ModuleCode], src.[Title], src.[IconSvgKey], src.[AreaName], src.[ControllerName], src.[ActionName], src.[RouteUrl], src.[RequiredPermissionCode], src.[DisplayOrder], 1);

-- 5. Seed realistic Indian non-prod demo accounts (all share demo password 'CmsDemo@2026!', PBKDF2-SHA256 100k iterations).
MERGE INTO [auth].[Users] AS target
USING (VALUES
    (N'admin.rahul',       N'admin.rahul@vitmkolkata.edu.in',       N'Rahul Sen',            N'r8EGKDD1SDhu/3nn0bvl0adTsHrSPN6ar+plhJ5qc3A=', N'Uoolyg98pHjqt5fmE0NqqA==', CAST(1 AS BIT)),
    (N'principal.ananya',  N'principal.ananya@vitmkolkata.edu.in',  N'Dr. Ananya Chatterjee', N'uj17g1b6OyBeDITFpNMBsb3lagFNzZ9o9/JW6TxGUR8=', N'x8NBRROATE16bFxkTovDug==', CAST(0 AS BIT)),
    (N'registrar.priya',   N'registrar.priya@vitmkolkata.edu.in',   N'Priya Nair',           N'529n13Cg64HxdBfzJdCQpxHrQ6HviTlsVy9YPOHAPYo=', N'mpEpwZOHE6nMWFSmZVG91g==', CAST(0 AS BIT)),
    (N'faculty.amit',      N'faculty.amit@vitmkolkata.edu.in',      N'Prof. Amit Kulkarni',  N'rLHfnCJW4wVNb52N0ZAbpkBuOfXp0F/tVAIUb9G9Xbs=', N'B6NEDqTMYrLX8uz28DkmqA==', CAST(0 AS BIT)),
    (N'accountant.vikram', N'accountant.vikram@vitmkolkata.edu.in', N'Vikram Bose',          N'roS1nv/FdEcJAWCsU7ykhXe8BDF4bTjM15hb27+rygg=', N'NEhWmb2tV7pRWxtpZlJqag==', CAST(1 AS BIT)),
    (N'exam.subhash',      N'exam.subhash@vitmkolkata.edu.in',      N'Subhash Roy',          N'KMvXg6Yhl9GYh+A/+csg6vmuP4ovs6Dck53kGbbtKss=', N'04Hrys1oSmBot6uHGofhOA==', CAST(1 AS BIT)),
    (N'student.sneha',     N'student.sneha@vitmkolkata.edu.in',     N'Sneha Das',            N'XP7EONHORI851vfiNkqIDMn14rJEdqCgQLbWwOfKtQU=', N'oBaWtq6uI7y3fNU6W7BrGA==', CAST(0 AS BIT)),
    (N'hod.arindam',       N'hod.arindam@vitmkolkata.edu.in',       N'Dr. Arindam Chatterjee', N'uj17g1b6OyBeDITFpNMBsb3lagFNzZ9o9/JW6TxGUR8=', N'x8NBRROATE16bFxkTovDug==', CAST(0 AS BIT)),
    (N'librarian.meera',   N'librarian.meera@vitmkolkata.edu.in',   N'Meera Sen',            N'uj17g1b6OyBeDITFpNMBsb3lagFNzZ9o9/JW6TxGUR8=', N'x8NBRROATE16bFxkTovDug==', CAST(0 AS BIT)),
    (N'warden.sanjay',     N'warden.sanjay@vitmkolkata.edu.in',     N'Sanjay Bose',          N'uj17g1b6OyBeDITFpNMBsb3lagFNzZ9o9/JW6TxGUR8=', N'x8NBRROATE16bFxkTovDug==', CAST(0 AS BIT)),
    (N'parent.sharma',     N'parent.sharma@vitmkolkata.edu.in',     N'Rajesh Sharma',        N'uj17g1b6OyBeDITFpNMBsb3lagFNzZ9o9/JW6TxGUR8=', N'x8NBRROATE16bFxkTovDug==', CAST(0 AS BIT))
) AS src ([Username], [Email], [FullName], [PasswordHash], [PasswordSalt], [IsTwoFactorEnabled])
ON target.[Username] = src.[Username]
WHEN NOT MATCHED THEN
    INSERT ([Username], [Email], [FullName], [PasswordHash], [PasswordSalt], [IsActive], [MustChangePassword], [IsTwoFactorEnabled], [FailedLoginCount])
    VALUES (src.[Username], src.[Email], src.[FullName], src.[PasswordHash], src.[PasswordSalt], 1, 0, src.[IsTwoFactorEnabled], 0);

-- 6. Link seeded demo accounts to their respective RBAC roles.
MERGE INTO [auth].[UserRoles] AS target
USING (
    SELECT u.[UserId], r.[RoleId]
    FROM (VALUES
        (N'admin.rahul',       N'SUPER_ADMIN'),
        (N'principal.ananya',  N'PRINCIPAL'),
        (N'registrar.priya',   N'REGISTRAR'),
        (N'faculty.amit',      N'FACULTY'),
        (N'accountant.vikram', N'ACCOUNTANT'),
        (N'exam.subhash',      N'EXAM_CONTROLLER'),
        (N'student.sneha',     N'STUDENT'),
        (N'hod.arindam',       N'HOD'),
        (N'librarian.meera',   N'LIBRARIAN'),
        (N'warden.sanjay',     N'WARDEN'),
        (N'parent.sharma',     N'PARENT')
    ) AS map ([Username], [RoleCode])
    INNER JOIN [auth].[Users] AS u ON u.[Username] = map.[Username]
    INNER JOIN [auth].[Roles] AS r ON r.[RoleCode] = map.[RoleCode]
) AS src
ON target.[UserId] = src.[UserId] AND target.[RoleId] = src.[RoleId]
WHEN NOT MATCHED THEN
    INSERT ([UserId], [RoleId])
    VALUES (src.[UserId], src.[RoleId]);

PRINT N'[01_Auth_Seed] Idempotent Auth roles, permissions, menus, and demo accounts applied.';
GO
