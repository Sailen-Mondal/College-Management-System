// Author: Anushka
// Date: 2026-12-03
// Purpose: Repository abstraction for Module 11 Hostel and Transport stored procedures.

using CMS.Models.HostelTransport;

namespace CMS.DataAccess.HostelTransport
{
    public interface IHostelTransportRepository
    {
        Task<IReadOnlyList<HostelDto>> ListHostelsAsync(bool? activeOnly = true, CancellationToken cancellationToken = default);
        Task<long> UpsertHostelAsync(UpsertHostelRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<HostelRoomDto>> ListHostelRoomsAsync(long? hostelId = null, bool availableOnly = false, CancellationToken cancellationToken = default);
        Task<long> UpsertHostelRoomAsync(UpsertHostelRoomRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<HostelAllocationDto>> ListHostelAllocationsAsync(long? hostelId = null, long? academicYearId = null, long? studentId = null, string? status = null, CancellationToken cancellationToken = default);
        Task<HostelAllocationResultDto> AllocateHostelBedAsync(AllocateHostelBedRequest request, CancellationToken cancellationToken = default);
        Task<int> VacateHostelBedAsync(long allocationId, DateTime? vacatedDate = null, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<HostelFeeChargeDto>> ListHostelChargesAsync(long? academicYearId = null, long? studentId = null, string? billingMonth = null, CancellationToken cancellationToken = default);
        Task<int> GenerateHostelChargesAsync(GenerateHostelChargesRequest request, CancellationToken cancellationToken = default);
        Task<int> MarkHostelChargeSyncedAsync(long chargeId, long feeDemandId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<TransportRouteDto>> ListTransportRoutesAsync(bool? activeOnly = true, CancellationToken cancellationToken = default);
        Task<long> UpsertTransportRouteAsync(UpsertTransportRouteRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<TransportStopDto>> ListTransportStopsAsync(long? routeId = null, CancellationToken cancellationToken = default);
        Task<long> UpsertTransportStopAsync(UpsertTransportStopRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<TransportVehicleDto>> ListTransportVehiclesAsync(long? routeId = null, CancellationToken cancellationToken = default);
        Task<long> UpsertTransportVehicleAsync(UpsertTransportVehicleRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<TransportAllocationDto>> ListTransportAllocationsAsync(long? routeId = null, long? academicYearId = null, long? studentId = null, string? status = null, CancellationToken cancellationToken = default);
        Task<TransportAllocationResultDto> AssignTransportPassAsync(AssignTransportPassRequest request, CancellationToken cancellationToken = default);
        Task<int> VacateTransportPassAsync(long transportAllocationId, DateTime? vacatedDate = null, CancellationToken cancellationToken = default);
    }
}
