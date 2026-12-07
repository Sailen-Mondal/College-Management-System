# CMS.DataAccess/Reports

## Overview
Provides the ADO.NET repository contract and SQL Server stored-procedure implementation for Module 14 Executive MIS KPIs, NAAC profile reporting, and DPDP Act compliance workflows (`audit` schema).

## Interface
- `[MisAndDpdpRepository.cs:IMisAndDpdpRepository]` - Repository contract exposing `GetKpiSummaryAsync`, `GetNaacProgramProfileAsync`, `ListConsentsAsync`, `RecordConsentAsync`, `ListErasuresAsync`, and `ProcessErasureAsync`.
- `[MisAndDpdpRepository.cs:SqlMisAndDpdpRepository]` - Sealed implementation executing `[audit].[usp_RPT_KpiSummary_Get]`, `[audit].[usp_RPT_NaacProfile_Get]`, `[audit].[usp_DPDP_Consent_List]`, `[audit].[usp_DPDP_Consent_Record]`, `[audit].[usp_DPDP_Erasure_List]`, and `[audit].[usp_DPDP_Erasure_Process]` via `ISqlHelper`.

## Invariants
- `SqlMisAndDpdpRepository` requires a non-null `ISqlHelper` instance at construction.
- `RecordConsentAsync` and `ProcessErasureAsync` reject null requests via `ArgumentNullException.ThrowIfNull`.
- `GetKpiSummaryAsync` returns a new default `ExecutiveKpiSummaryDto` if `[audit].[usp_RPT_KpiSummary_Get]` returns no row.

## Side Effects
- Executes cross-module MIS/NAAC aggregation queries and mutates DPDP consent logs and PII erasure request states in the `[audit]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
