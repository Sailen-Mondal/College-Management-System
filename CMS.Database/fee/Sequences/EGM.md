# CMS.Database/fee/Sequences

## Overview
Defines the monotonic numeric sequence in the `fee` schema used to generate unique fee payment receipt numbers (`REC-FY26-xxxxxx`).

## Interface
- `[SeqReceiptNumber.sql:fee.SeqReceiptNumber]`: `BIGINT` sequence with `START WITH 10001` and `INCREMENT BY 1`.

## Invariants
- Strictly monotonic `BIGINT` starting at `10001`, incrementing by `1` per `NEXT VALUE FOR` call.

## Side Effects
- Static DDL definition creating `[fee].[SeqReceiptNumber]`; incremented at runtime by `fee.usp_FEE_Payment_Record` and `fee.usp_FEE_Webhook_ProcessPayment`.

## Verification
- Run: `powershell -ExecutionPolicy Bypass -File scripts/sync-local-db.ps1` and `dotnet test CMS.Tests/CMS.Tests.csproj`
