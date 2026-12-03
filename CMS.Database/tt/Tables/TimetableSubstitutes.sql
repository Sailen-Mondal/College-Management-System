-- Author: Anushka
-- Date: 2026-12-02
-- Purpose: Stores date-specific faculty substitute arrangements linked to approved faculty leave requests (FR-TT-04).

CREATE TABLE [tt].[TimetableSubstitutes]
(
    [SubstituteAssignmentId] BIGINT        IDENTITY(1, 1) NOT NULL,
    [TimetableEntryId]       BIGINT        NOT NULL,
    [LeaveRequestId]         BIGINT        NULL,
    [SubstitutionDate]       DATE          NOT NULL,
    [OriginalFacultyId]      BIGINT        NOT NULL,
    [SubstituteFacultyId]    BIGINT        NOT NULL,
    [Status]                 NVARCHAR(24)  NOT NULL CONSTRAINT [DF_tt_TimetableSubstitutes_Status] DEFAULT (N'Assigned'),
    [Remarks]                NVARCHAR(300) NULL,
    [AssignedByUserId]       BIGINT        NULL,
    [CreatedAtUtc]           DATETIME2(3)  NOT NULL CONSTRAINT [DF_tt_TimetableSubstitutes_CreatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc]           DATETIME2(3)  NOT NULL CONSTRAINT [DF_tt_TimetableSubstitutes_UpdatedAtUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_tt_TimetableSubstitutes] PRIMARY KEY CLUSTERED ([SubstituteAssignmentId] ASC),
    CONSTRAINT [FK_tt_TimetableSubstitutes_Entry] FOREIGN KEY ([TimetableEntryId]) REFERENCES [tt].[TimetableEntries] ([TimetableEntryId]),
    CONSTRAINT [FK_tt_TimetableSubstitutes_LeaveRequest] FOREIGN KEY ([LeaveRequestId]) REFERENCES [fac].[FacultyLeaveRequests] ([LeaveRequestId]),
    CONSTRAINT [FK_tt_TimetableSubstitutes_OrigFaculty] FOREIGN KEY ([OriginalFacultyId]) REFERENCES [fac].[FacultyProfiles] ([FacultyId]),
    CONSTRAINT [FK_tt_TimetableSubstitutes_SubFaculty] FOREIGN KEY ([SubstituteFacultyId]) REFERENCES [fac].[FacultyProfiles] ([FacultyId]),
    CONSTRAINT [CK_tt_TimetableSubstitutes_DifferentFaculty] CHECK ([SubstituteFacultyId] <> [OriginalFacultyId]),
    CONSTRAINT [CK_tt_TimetableSubstitutes_Status] CHECK ([Status] IN (N'Assigned', N'Confirmed', N'Completed', N'Cancelled'))
);
GO

CREATE UNIQUE NONCLUSTERED INDEX [UX_tt_TimetableSubstitutes_EntryDate_Active]
    ON [tt].[TimetableSubstitutes] ([TimetableEntryId] ASC, [SubstitutionDate] ASC)
    WHERE ([Status] <> N'Cancelled');
GO

CREATE NONCLUSTERED INDEX [IX_tt_TimetableSubstitutes_DateSubStatus]
    ON [tt].[TimetableSubstitutes] ([SubstitutionDate] ASC, [SubstituteFacultyId] ASC, [Status] ASC)
    INCLUDE ([TimetableEntryId], [OriginalFacultyId], [LeaveRequestId]);
GO
