# CMS.Database/comm

## Overview
Groups the database tables and stored procedures for the Communication and Outbox (`comm`) schema, supporting institutional notices, audience targeting, academic events, helpdesk tickets, in-app notifications, templates, transactional outbox queue processing, and the Dev/UAT SMS sandbox.

## Subdirectories & Boundaries
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - 33 stored procedures for academic events, helpdesk tickets/comments, notices/targeting, notification templates, in-app notifications, outbox claiming/retry/dead-letter, and SMS sandbox logging.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - 9 tables (`AcademicEvents`, `HelpdeskTickets`, `HelpdeskTicketComments`, `InAppNotifications`, `Notices`, `NoticeTargets`, `NotificationTemplates`, `OutboxJobs`, `SmsSandboxMessages`).
