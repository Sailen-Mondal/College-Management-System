-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Idempotent MERGE seed data for Notification Templates, Targeted Notices, Academic Events, Helpdesk Tickets, and In-App Notifications (FR-COM-01..04).

-- 1. Seed default Email, SMS, and In-App notification templates.
MERGE INTO [comm].[NotificationTemplates] AS target
USING (VALUES
    (
        N'AUTH_PASSWORD_RESET_OTP',
        N'Password Reset OTP (Email)',
        N'EMAIL',
        N'CMS Password Reset Verification Code',
        N'Dear {{RecipientName}}, your password reset OTP is {{OtpCode}}. It expires in {{ExpiryMinutes}} minutes.',
        NULL
    ),
    (
        N'AUTH_2FA_OTP',
        N'Two-Factor Login OTP (SMS Sandbox / DLT)',
        N'SMS',
        NULL,
        N'VITM CMS login OTP is {{OtpCode}}. Valid for {{ExpiryMinutes}} minutes. Do not share with anyone.',
        N'DLT-TMPL-AUTH-2FA'
    ),
    (
        N'ADM_APPLICATION_RECEIVED',
        N'Admission Application Acknowledgement (Email)',
        N'EMAIL',
        N'Application Received - {{ApplicationNo}}',
        N'Dear {{ApplicantName}}, we have received your application {{ApplicationNo}} for {{ProgramName}}.',
        NULL
    ),
    (
        N'ATT_LOW_ATTENDANCE_ALERT',
        N'Low Attendance Alert Below 75% (SMS Sandbox / DLT)',
        N'SMS',
        NULL,
        N'Alert: Attendance for {{StudentName}} in {{CourseCode}} is {{Percentage}}% (below 75%). Please ensure regular attendance.',
        N'DLT-TMPL-ATT-75'
    ),
    (
        N'FEE_PAYMENT_RECEIPT',
        N'Online Fee Payment Receipt (Email)',
        N'EMAIL',
        N'Fee Receipt {{ReceiptNo}} - INR {{AmountInr}}',
        N'Dear {{StudentName}}, payment of INR {{AmountInr}} has been received against receipt {{ReceiptNo}}.',
        NULL
    ),
    (
        N'COM_GENERAL_NOTICE',
        N'Institutional Circular Notification (Email)',
        N'EMAIL',
        N'Notice: {{NoticeTitle}}',
        N'{{NoticeSummary}} Visit the CMS Notice Board for full details.',
        NULL
    ),
    (
        N'COM_NOTICE_INAPP',
        N'Notice Circular Alert (In-App Bell)',
        N'INAPP',
        N'New Circular: {{NoticeTitle}}',
        N'{{NoticeSummary}}',
        NULL
    ),
    (
        N'COM_HELPDESK_UPDATE',
        N'Helpdesk Ticket Status Update (In-App Bell)',
        N'INAPP',
        N'Ticket {{TicketNumber}} Updated',
        N'Your helpdesk ticket {{TicketNumber}} status changed to {{Status}}.',
        NULL
    )
) AS src ([TemplateCode], [TemplateName], [Channel], [SubjectTemplate], [BodyTemplate], [DltTemplateId])
ON target.[TemplateCode] = src.[TemplateCode]
WHEN NOT MATCHED THEN
    INSERT ([TemplateCode], [TemplateName], [Channel], [SubjectTemplate], [BodyTemplate], [DltTemplateId], [IsActive])
    VALUES (src.[TemplateCode], src.[TemplateName], src.[Channel], src.[SubjectTemplate], src.[BodyTemplate], src.[DltTemplateId], 1);

-- 2. Resolve seeded Indian academic and auth references.
DECLARE @ActiveYearId BIGINT = (SELECT TOP (1) [AcademicYearId] FROM [mst].[AcademicYears] WHERE [YearCode] = N'2026-27');
DECLARE @CseDeptId BIGINT = (SELECT TOP (1) [DepartmentId] FROM [mst].[Departments] WHERE [DepartmentCode] = N'CSE');
DECLARE @BtechCseId BIGINT = (SELECT TOP (1) [ProgramId] FROM [mst].[Programs] WHERE [ProgramCode] = N'BTECH-CSE');
DECLARE @RegistrarUserId BIGINT = (SELECT TOP (1) [UserId] FROM [auth].[Users] WHERE [Username] = N'registrar.priya');
DECLARE @FacultyUserId BIGINT = (SELECT TOP (1) [UserId] FROM [auth].[Users] WHERE [Username] = N'faculty.amit');
DECLARE @StudentUserId BIGINT = (SELECT TOP (1) [UserId] FROM [auth].[Users] WHERE [Username] = N'student.sneha');

-- 3. Seed targeted Indian notices and circulars (FR-COM-01).
MERGE INTO [comm].[Notices] AS target
USING (VALUES
    (
        N'VITM-CIR-2026-001',
        N'Academic Session 2026-27 Class Commencement and Orientation Circular',
        N'Academic',
        N'Important',
        N'All UG and PG departments commence odd-semester lectures on 15-Jul-2026 at Salt Lake Campus.',
        N'All faculty members, staff, and students of Vidyasagar Institute of Technology and Management are informed that Odd Semester 2026-27 classes begin on 15-Jul-2026 at 09:30 IST. Attendance tracking starts from Day 1.',
        CAST(1 AS BIT),
        N'Published',
        @ActiveYearId,
        CAST('2026-07-01T04:30:00' AS DATETIME2(3)),
        CAST('2027-06-30T18:29:59' AS DATETIME2(3)),
        @RegistrarUserId,
        N'Priya Nair',
        @RegistrarUserId
    ),
    (
        N'VITM-CIR-2026-002',
        N'B.Tech CSE Mini-Project Synopsis and Lab Batch Allocation Schedule',
        N'Academic',
        N'Normal',
        N'CSE Batch 2026-2030 students must submit team preferences to the CSE Coordinator before 25-Aug-2026.',
        N'Students enrolled in B.Tech CSE (Batch 2026-2030) are requested to submit project group details in CSE Block Lab-2 before 25-Aug-2026. Faculty mentors will publish batch schedules on the Timetable portal.',
        CAST(0 AS BIT),
        N'Published',
        @ActiveYearId,
        CAST('2026-08-05T05:00:00' AS DATETIME2(3)),
        CAST('2027-06-30T18:29:59' AS DATETIME2(3)),
        @RegistrarUserId,
        N'Priya Nair',
        @RegistrarUserId
    ),
    (
        N'VITM-CIR-2026-003',
        N'End-Semester Examination Form Fill-Up and Tuition Dues Clearance',
        N'Examination',
        N'Urgent',
        N'Hall ticket eligibility requires 75% minimum attendance and full semester fee clearance.',
        N'Students and parents are reminded that end-semester examination form registration closes on 15-Nov-2026. Ensure all tuition and library dues are cleared via the Fee portal prior to form verification.',
        CAST(1 AS BIT),
        N'Published',
        @ActiveYearId,
        CAST('2026-10-20T06:00:00' AS DATETIME2(3)),
        CAST('2027-06-30T18:29:59' AS DATETIME2(3)),
        @RegistrarUserId,
        N'Priya Nair',
        @RegistrarUserId
    )
) AS src (
    [NoticeNumber], [Title], [Category], [Priority], [Summary], [Body],
    [IsPinned], [Status], [AcademicYearId], [PublishedAtUtc], [ExpiresAtUtc],
    [CreatedByUserId], [CreatedByName], [PublishedByUserId]
)
ON target.[NoticeNumber] = src.[NoticeNumber]
WHEN NOT MATCHED THEN
    INSERT (
        [NoticeNumber], [Title], [Category], [Priority], [Summary], [Body],
        [IsPinned], [Status], [AcademicYearId], [PublishedAtUtc], [ExpiresAtUtc],
        [CreatedByUserId], [CreatedByName], [PublishedByUserId]
    )
    VALUES (
        src.[NoticeNumber], src.[Title], src.[Category], src.[Priority], src.[Summary], src.[Body],
        src.[IsPinned], src.[Status], src.[AcademicYearId], src.[PublishedAtUtc], src.[ExpiresAtUtc],
        src.[CreatedByUserId], src.[CreatedByName], src.[PublishedByUserId]
    );

DECLARE @Notice1Id BIGINT = (SELECT [NoticeId] FROM [comm].[Notices] WHERE [NoticeNumber] = N'VITM-CIR-2026-001');
DECLARE @Notice2Id BIGINT = (SELECT [NoticeId] FROM [comm].[Notices] WHERE [NoticeNumber] = N'VITM-CIR-2026-002');
DECLARE @Notice3Id BIGINT = (SELECT [NoticeId] FROM [comm].[Notices] WHERE [NoticeNumber] = N'VITM-CIR-2026-003');

IF @Notice1Id IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM [comm].[NoticeTargets] WHERE [NoticeId] = @Notice1Id)
BEGIN
    INSERT INTO [comm].[NoticeTargets] ([NoticeId], [TargetRoleCode], [DepartmentId], [ProgramId], [BatchLabel])
    VALUES (@Notice1Id, N'ALL', NULL, NULL, NULL);
END;

IF @Notice2Id IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM [comm].[NoticeTargets] WHERE [NoticeId] = @Notice2Id)
BEGIN
    INSERT INTO [comm].[NoticeTargets] ([NoticeId], [TargetRoleCode], [DepartmentId], [ProgramId], [BatchLabel])
    VALUES
        (@Notice2Id, N'STUDENT', @CseDeptId, @BtechCseId, N'2026-2030'),
        (@Notice2Id, N'FACULTY', @CseDeptId, @BtechCseId, N'2026-2030');
END;

IF @Notice3Id IS NOT NULL
   AND NOT EXISTS (SELECT 1 FROM [comm].[NoticeTargets] WHERE [NoticeId] = @Notice3Id)
BEGIN
    INSERT INTO [comm].[NoticeTargets] ([NoticeId], [TargetRoleCode], [DepartmentId], [ProgramId], [BatchLabel])
    VALUES
        (@Notice3Id, N'STUDENT', NULL, NULL, NULL),
        (@Notice3Id, N'PARENT', NULL, NULL, NULL);
END;

-- 4. Seed realistic Indian Academic Events Calendar entries (FR-COM-03).
MERGE INTO [comm].[AcademicEvents] AS target
USING (VALUES
    (
        @ActiveYearId,
        NULL,
        N'First-Year B.Tech Orientation and Induction Programme',
        N'Academic',
        N'Welcome address by Principal Dr. Ananya Chatterjee, anti-ragging briefing, and department walkthrough.',
        N'Main Auditorium, Block A',
        CAST('2026-07-15T04:00:00' AS DATETIME2(3)),
        CAST('2026-07-15T10:30:00' AS DATETIME2(3)),
        CAST(0 AS BIT),
        N'ALL',
        N'Scheduled',
        @RegistrarUserId,
        N'Priya Nair'
    ),
    (
        @ActiveYearId,
        @CseDeptId,
        N'Prayukti 2026 - Annual Technical Symposium and Hackathon',
        N'Technical',
        N'24-hour coding hackathon, AI paper showcase, and robotics exhibition hosted by Dept. of CSE.',
        N'Central Seminar Hall and CSE Labs',
        CAST('2026-09-18T03:30:00' AS DATETIME2(3)),
        CAST('2026-09-19T12:00:00' AS DATETIME2(3)),
        CAST(0 AS BIT),
        N'STUDENT',
        N'Scheduled',
        @RegistrarUserId,
        N'Priya Nair'
    ),
    (
        @ActiveYearId,
        NULL,
        N'Odd Semester Mid-Term Internal Assessment Window',
        N'Examination',
        N'Mid-term written tests for all UG and PG courses across Academic Blocks A, B, and C.',
        N'All Examination Halls',
        CAST('2026-09-28T00:00:00' AS DATETIME2(3)),
        CAST('2026-10-03T23:59:00' AS DATETIME2(3)),
        CAST(1 AS BIT),
        N'ALL',
        N'Scheduled',
        @RegistrarUserId,
        N'Priya Nair'
    ),
    (
        @ActiveYearId,
        NULL,
        N'Srijan 2027 - Annual Cultural Fest and Alumni Conclave',
        N'Cultural',
        N'Inter-college cultural showcase, Rabindra Sangeet evening, and alumni mentorship meet.',
        N'VITM Main Campus Ground',
        CAST('2027-02-14T04:30:00' AS DATETIME2(3)),
        CAST('2027-02-15T14:30:00' AS DATETIME2(3)),
        CAST(0 AS BIT),
        N'ALL',
        N'Scheduled',
        @RegistrarUserId,
        N'Priya Nair'
    )
) AS src (
    [AcademicYearId], [DepartmentId], [Title], [EventType], [Description], [Venue],
    [StartDateTimeUtc], [EndDateTimeUtc], [IsAllDay], [AudienceRoleCode], [Status],
    [CreatedByUserId], [CreatedByName]
)
ON target.[Title] = src.[Title] AND target.[StartDateTimeUtc] = src.[StartDateTimeUtc]
WHEN NOT MATCHED THEN
    INSERT (
        [AcademicYearId], [DepartmentId], [Title], [EventType], [Description], [Venue],
        [StartDateTimeUtc], [EndDateTimeUtc], [IsAllDay], [AudienceRoleCode], [Status],
        [CreatedByUserId], [CreatedByName]
    )
    VALUES (
        src.[AcademicYearId], src.[DepartmentId], src.[Title], src.[EventType], src.[Description], src.[Venue],
        src.[StartDateTimeUtc], src.[EndDateTimeUtc], src.[IsAllDay], src.[AudienceRoleCode], src.[Status],
        src.[CreatedByUserId], src.[CreatedByName]
    );

-- 5. Seed Helpdesk / Grievance tickets and comment thread (FR-COM-04).
IF @StudentUserId IS NOT NULL
BEGIN
    MERGE INTO [comm].[HelpdeskTickets] AS target
    USING (VALUES
        (
            N'HDK-2026-000001',
            @StudentUserId,
            N'Sneha Das',
            N'STUDENT',
            @CseDeptId,
            N'ITSupport',
            N'Medium',
            N'Campus Wi-Fi Portal Authentication Timeout in CSE Lab 2',
            N'Unable to connect laptop to VITM-Student-5G network in CSE Lab 2 after password update.',
            N'InProgress',
            @RegistrarUserId,
            N'Priya Nair',
            NULL
        )
    ) AS src (
        [TicketNumber], [RaisedByUserId], [RaisedByName], [RaisedByRole], [DepartmentId],
        [Category], [Priority], [Subject], [Description], [Status],
        [AssignedToUserId], [AssignedToName], [ResolutionNotes]
    )
    ON target.[TicketNumber] = src.[TicketNumber]
    WHEN NOT MATCHED THEN
        INSERT (
            [TicketNumber], [RaisedByUserId], [RaisedByName], [RaisedByRole], [DepartmentId],
            [Category], [Priority], [Subject], [Description], [Status],
            [AssignedToUserId], [AssignedToName], [ResolutionNotes]
        )
        VALUES (
            src.[TicketNumber], src.[RaisedByUserId], src.[RaisedByName], src.[RaisedByRole], src.[DepartmentId],
            src.[Category], src.[Priority], src.[Subject], src.[Description], src.[Status],
            src.[AssignedToUserId], src.[AssignedToName], src.[ResolutionNotes]
        );

    DECLARE @Ticket1Id BIGINT = (SELECT [TicketId] FROM [comm].[HelpdeskTickets] WHERE [TicketNumber] = N'HDK-2026-000001');
    IF @Ticket1Id IS NOT NULL
       AND NOT EXISTS (SELECT 1 FROM [comm].[HelpdeskTicketComments] WHERE [TicketId] = @Ticket1Id)
    BEGIN
        INSERT INTO [comm].[HelpdeskTicketComments]
            ([TicketId], [AuthorUserId], [AuthorName], [AuthorRole], [CommentText], [IsInternalNote])
        VALUES
            (@Ticket1Id, @StudentUserId, N'Sneha Das', N'STUDENT', N'Attached MAC address details at the CSE Lab desk for verification.', 0);

        IF @RegistrarUserId IS NOT NULL
        BEGIN
            INSERT INTO [comm].[HelpdeskTicketComments]
                ([TicketId], [AuthorUserId], [AuthorName], [AuthorRole], [CommentText], [IsInternalNote])
            VALUES
                (@Ticket1Id, @RegistrarUserId, N'Priya Nair', N'REGISTRAR', N'Forwarded to Network Operations Desk. Radius cache sync scheduled for today.', 0),
                (@Ticket1Id, @RegistrarUserId, N'Priya Nair', N'REGISTRAR', N'Internal Note: Verify VLAN-24 ACL entry for CSE Lab 2 AP.', 1);
        END;
    END;

    -- 6. Seed In-App Notifications for demo student (FR-COM-02).
    IF NOT EXISTS (
        SELECT 1
        FROM [comm].[InAppNotifications]
        WHERE [UserId] = @StudentUserId
          AND [Title] = N'Urgent Circular: Exam Form Fill-Up'
    )
    BEGIN
        INSERT INTO [comm].[InAppNotifications]
            ([UserId], [Title], [Message], [Category], [LinkUrl], [IsRead])
        VALUES
            (@StudentUserId, N'Urgent Circular: Exam Form Fill-Up', N'End-semester exam registration closes on 15-Nov-2026. Ensure fee clearance.', N'Notice', N'/Communication?tab=notices', 0),
            (@StudentUserId, N'Ticket HDK-2026-000001 Updated', N'Your IT support ticket is now In Progress with Priya Nair.', N'Helpdesk', N'/Communication?tab=helpdesk', 0);
    END;
END;

IF @FacultyUserId IS NOT NULL
BEGIN
    MERGE INTO [comm].[HelpdeskTickets] AS target
    USING (VALUES
        (
            N'HDK-2026-000002',
            @FacultyUserId,
            N'Prof. Amit Kulkarni',
            N'FACULTY',
            @CseDeptId,
            N'Academic',
            N'Low',
            N'Smart Board HDMI Cable Replacement in Lecture Hall C-204',
            N'The HDMI port on the podium of C-204 has intermittent display signal during morning lectures.',
            N'Open',
            NULL,
            NULL,
            NULL
        )
    ) AS src (
        [TicketNumber], [RaisedByUserId], [RaisedByName], [RaisedByRole], [DepartmentId],
        [Category], [Priority], [Subject], [Description], [Status],
        [AssignedToUserId], [AssignedToName], [ResolutionNotes]
    )
    ON target.[TicketNumber] = src.[TicketNumber]
    WHEN NOT MATCHED THEN
        INSERT (
            [TicketNumber], [RaisedByUserId], [RaisedByName], [RaisedByRole], [DepartmentId],
            [Category], [Priority], [Subject], [Description], [Status],
            [AssignedToUserId], [AssignedToName], [ResolutionNotes]
        )
        VALUES (
            src.[TicketNumber], src.[RaisedByUserId], src.[RaisedByName], src.[RaisedByRole], src.[DepartmentId],
            src.[Category], src.[Priority], src.[Subject], src.[Description], src.[Status],
            src.[AssignedToUserId], src.[AssignedToName], src.[ResolutionNotes]
        );
END;

PRINT N'[12_Communication_Seed] Idempotent templates, notices, events, helpdesk tickets, and notifications applied.';
GO
