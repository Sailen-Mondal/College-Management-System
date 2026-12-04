-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Stores audit history of semester promotions, detentions, and pass-outs (FR-STU-03, FR-STU-04).

CREATE TABLE [sis].[StudentPromotions]
(
    [PromotionId]      BIGINT        IDENTITY(1, 1) NOT NULL,
    [AcademicYearId]   BIGINT        NOT NULL,
    [StudentId]        BIGINT        NOT NULL,
    [FromSemester]     INT           NOT NULL,
    [ToSemester]       INT           NOT NULL,
    [Decision]         NVARCHAR(24)  NOT NULL,
    [Remarks]          NVARCHAR(250) NULL,
    [PromotedByUserId] BIGINT        NULL,
    [CreatedAtUtc]     DATETIME2(3)  NOT NULL CONSTRAINT [DF_sis_Promotions_CreatedAt] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_sis_StudentPromotions] PRIMARY KEY CLUSTERED ([PromotionId] ASC),
    CONSTRAINT [FK_sis_Promotions_Student] FOREIGN KEY ([StudentId]) REFERENCES [sis].[Students] ([StudentId]),
    CONSTRAINT [CK_sis_Promotions_Decision] CHECK ([Decision] IN (N'Promoted', N'Detained', N'PassedOut'))
);
GO
