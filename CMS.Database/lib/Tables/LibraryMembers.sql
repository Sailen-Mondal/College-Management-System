-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores registered library borrower cards (Student/Faculty/Staff) with soft SIS linkage (FR-LIB-02).

CREATE TABLE [lib].[LibraryMembers]
(
    [MemberId]     BIGINT        IDENTITY(1, 1) NOT NULL,
    [MemberCode]   NVARCHAR(32)  NOT NULL,
    [MemberType]   NVARCHAR(32)  NOT NULL,
    [StudentId]    BIGINT        NULL,
    [FacultyId]    BIGINT        NULL,
    [UserId]       BIGINT        NULL,
    [FullName]     NVARCHAR(150) NOT NULL,
    [Email]        NVARCHAR(256) NULL,
    [Mobile]       NVARCHAR(20)  NULL,
    [DepartmentId] BIGINT        NULL,
    [IsBlocked]    BIT           NOT NULL CONSTRAINT [DF_lib_Members_IsBlocked] DEFAULT (0),
    [BlockReason]  NVARCHAR(250) NULL,
    [IsActive]     BIT           NOT NULL CONSTRAINT [DF_lib_Members_IsActive] DEFAULT (1),
    [CreatedAtUtc] DATETIME2(3)  NOT NULL CONSTRAINT [DF_lib_Members_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    [UpdatedAtUtc] DATETIME2(3)  NOT NULL CONSTRAINT [DF_lib_Members_UpdatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_lib_LibraryMembers] PRIMARY KEY CLUSTERED ([MemberId] ASC),
    CONSTRAINT [UQ_lib_LibraryMembers_Code] UNIQUE ([MemberCode]),
    CONSTRAINT [FK_lib_Members_Department] FOREIGN KEY ([DepartmentId]) REFERENCES [mst].[Departments] ([DepartmentId]),
    CONSTRAINT [FK_lib_Members_Faculty] FOREIGN KEY ([FacultyId]) REFERENCES [fac].[FacultyProfiles] ([FacultyId]),
    CONSTRAINT [FK_lib_Members_User] FOREIGN KEY ([UserId]) REFERENCES [auth].[Users] ([UserId]),
    CONSTRAINT [CK_lib_LibraryMembers_Type] CHECK ([MemberType] IN (N'Student', N'Faculty', N'Staff'))
);
GO

CREATE NONCLUSTERED INDEX [IX_lib_LibraryMembers_Student_Faculty]
    ON [lib].[LibraryMembers] ([StudentId], [FacultyId]);
GO
