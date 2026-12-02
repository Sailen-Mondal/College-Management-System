-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Idempotent MERGE seed data for default Email and SMS notification templates (FR-COM-02).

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
    )
) AS src ([TemplateCode], [TemplateName], [Channel], [SubjectTemplate], [BodyTemplate], [DltTemplateId])
ON target.[TemplateCode] = src.[TemplateCode]
WHEN NOT MATCHED THEN
    INSERT ([TemplateCode], [TemplateName], [Channel], [SubjectTemplate], [BodyTemplate], [DltTemplateId], [IsActive])
    VALUES (src.[TemplateCode], src.[TemplateName], src.[Channel], src.[SubjectTemplate], src.[BodyTemplate], src.[DltTemplateId], 1);

PRINT N'[12_Communication_Seed] Idempotent notification templates applied.';
GO
