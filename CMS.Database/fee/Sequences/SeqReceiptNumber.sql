-- Author: Anushka
-- Date: 2026-12-03
-- Purpose: Sequential financial-year counter receipt numbering sequence for Fees & Finance (FR-FEE-05).

CREATE SEQUENCE [fee].[SeqReceiptNumber]
    AS BIGINT
    START WITH 10001
    INCREMENT BY 1;
GO
