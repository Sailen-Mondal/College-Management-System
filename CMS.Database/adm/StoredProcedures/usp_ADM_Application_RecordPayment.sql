-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Marks an online application fee as Paid with payment gateway reference (FR-ADM-03).

CREATE PROCEDURE [adm].[usp_ADM_Application_RecordPayment]
    @ApplicationId    BIGINT,
    @PaymentReference NVARCHAR(64)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    UPDATE [adm].[Applications]
    SET
        [PaymentStatus]    = N'Paid',
        [PaymentReference] = @PaymentReference,
        [FeePaidAtUtc]     = SYSUTCDATETIME(),
        [UpdatedAtUtc]     = SYSUTCDATETIME()
    WHERE [ApplicationId] = @ApplicationId;

    SELECT @@ROWCOUNT AS [RowsAffected];
END;
GO
