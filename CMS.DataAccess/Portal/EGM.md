# CMS.DataAccess/Portal

## Overview
Provides the ADO.NET repository contract and SQL Server stored-procedure implementation for Module 13 Student and Parent Portal profile update requests (`sis` schema).

## Interface
- `[PortalRepository.cs:IPortalRepository]` - Repository contract exposing `ListProfileRequestsAsync`, `CreateProfileRequestAsync`, and `ReviewProfileRequestAsync`.
- `[PortalRepository.cs:SqlPortalRepository]` - Sealed implementation executing `[sis].[usp_POR_ProfileRequest_List]`, `[sis].[usp_POR_ProfileRequest_Create]`, and `[sis].[usp_POR_ProfileRequest_Review]` via `ISqlHelper`.

## Invariants
- `SqlPortalRepository` requires a non-null `ISqlHelper` instance at construction.
- `CreateProfileRequestAsync` validates non-null `SubmitProfileUpdateRequest` via `ArgumentNullException.ThrowIfNull`.
- All queries and state transitions operate strictly through `[sis].[usp_POR_ProfileRequest_*]` stored procedures.

## Side Effects
- Reads, inserts, and reviews student contact/address update requests in the `[sis]` SQL schema.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
