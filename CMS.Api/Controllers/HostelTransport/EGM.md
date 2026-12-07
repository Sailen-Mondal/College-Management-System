# HostelTransport Controllers

## Overview
REST API v1 controller and FluentValidation request validators for Module 11 Hostel and Transport Management, exposing hostels, hostel rooms, bed allocations and vacates, monthly hostel charge generation, transport routes, stops, vehicles, and transport pass assignments and vacates.

## Interface
- `[HostelTransportController.cs:HostelTransportController]` - `[ApiController]`, `[Authorize]`, `[Route("api/v1/hostel-transport")]`; constructor `HostelTransportController(IHostelTransportService service, IServiceProvider serviceProvider)`.
- `[HostelTransportController.cs:ListHostels]` - `[HttpGet("hostels")]`; lists hostels (`activeOnly = true`).
- `[HostelTransportController.cs:UpsertHostel]` - `[HttpPost("hostels")]`; creates or updates a hostel.
- `[HostelTransportController.cs:ListRooms]` - `[HttpGet("hostel-rooms")]`; lists hostel rooms (`availableOnly = false`).
- `[HostelTransportController.cs:UpsertRoom]` - `[HttpPost("hostel-rooms")]`; creates or updates a hostel room.
- `[HostelTransportController.cs:ListHostelAllocations]` - `[HttpGet("hostel-allocations")]`; lists bed allocations.
- `[HostelTransportController.cs:AllocateBed]` - `[HttpPost("hostel-allocations")]`; allocates a hostel bed.
- `[HostelTransportController.cs:VacateBed]` - `[HttpPost("hostel-allocations/{allocationId:long}/vacate")]`; vacates a hostel bed allocation.
- `[HostelTransportController.cs:ListHostelCharges]` - `[HttpGet("hostel-charges")]`; lists monthly hostel charges.
- `[HostelTransportController.cs:GenerateHostelCharges]` - `[HttpPost("hostel-charges/generate")]`; generates monthly hostel charges.
- `[HostelTransportController.cs:ListRoutes]` - `[HttpGet("routes")]`; lists transport routes (`activeOnly = true`).
- `[HostelTransportController.cs:UpsertRoute]` - `[HttpPost("routes")]`; creates or updates a transport route.
- `[HostelTransportController.cs:ListStops]` - `[HttpGet("stops")]`; lists route stops.
- `[HostelTransportController.cs:UpsertStop]` - `[HttpPost("stops")]`; creates or updates a route stop.
- `[HostelTransportController.cs:ListVehicles]` - `[HttpGet("vehicles")]`; lists transport vehicles.
- `[HostelTransportController.cs:UpsertVehicle]` - `[HttpPost("vehicles")]`; creates or updates a transport vehicle.
- `[HostelTransportController.cs:ListTransportAllocations]` - `[HttpGet("transport-allocations")]`; lists transport pass allocations.
- `[HostelTransportController.cs:AssignTransport]` - `[HttpPost("transport-allocations")]`; assigns a transport pass.
- `[HostelTransportController.cs:VacateTransport]` - `[HttpPost("transport-allocations/{transportAllocationId:long}/vacate")]`; vacates a transport pass allocation.
- `[HostelTransportValidators.cs:UpsertHostelValidator]` - `AbstractValidator<UpsertHostelRequest>`.
- `[HostelTransportValidators.cs:UpsertHostelRoomValidator]` - `AbstractValidator<UpsertHostelRoomRequest>`.
- `[HostelTransportValidators.cs:UpsertTransportRouteValidator]` - `AbstractValidator<UpsertTransportRouteRequest>`.
- `[HostelTransportValidators.cs:UpsertTransportStopValidator]` - `AbstractValidator<UpsertTransportStopRequest>`.
- `[HostelTransportValidators.cs:UpsertTransportVehicleValidator]` - `AbstractValidator<UpsertTransportVehicleRequest>`.
- `[HostelTransportValidators.cs:AllocateHostelBedValidator]` - `AbstractValidator<AllocateHostelBedRequest>`.
- `[HostelTransportValidators.cs:GenerateHostelChargesValidator]` - `AbstractValidator<GenerateHostelChargesRequest>`.
- `[HostelTransportValidators.cs:AssignTransportPassValidator]` - `AbstractValidator<AssignTransportPassRequest>`.

## Invariants
- Constructor guards `service` and `serviceProvider` with `ArgumentNullException.ThrowIfNull`.
- Class-level `[Authorize]` applies to all endpoints (no endpoint-level role or policy attributes).
- `ValidateAsync<T>` resolves optional `IValidator<T>` from `IServiceProvider` and runs `ValidateAndThrowAsync` on `UpsertHostel`, `UpsertRoom`, `AllocateBed`, `GenerateHostelCharges`, `UpsertRoute`, `UpsertStop`, `UpsertVehicle`, and `AssignTransport`.
- `AllocateBed` and `AssignTransport` catch `InvalidOperationException` and return HTTP 409 Conflict via `ApiEnvelope<T>.Fail`.
- `HostelTransportValidators` enforce `HostelTransportConstants.HostelTypes`, `RoomTypes`, `VehicleTypes`, non-negative fees, capacity bounds (`BedCapacity` 1..20, `SeatCapacity` 1..100, `FloorNumber` 0..50, `StopOrder` 1..200), and `BillingMonth` matching `^\d{4}-\d{2}$`.
- Correlation ID resolves from `HttpContext.Items[SecurityConstants.CorrelationIdHeader]` with fallback to `HttpContext.TraceIdentifier`.

## Side Effects
- Delegates all hostel, room, bed allocation, charge generation, route, stop, vehicle, and transport pass operations to `IHostelTransportService`.
- Resolves `IValidator<T>` instances from `IServiceProvider`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
