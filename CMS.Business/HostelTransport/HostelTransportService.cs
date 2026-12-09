// Author: Anushka
// Date: 2026-12-03
// Purpose: Business service enforcing Warden/Admin RBAC, student/parent IDOR checks, capacity guards, and fee charge generation.

using System.Globalization;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.HostelTransport;
using CMS.Models.Common;
using CMS.Models.HostelTransport;

namespace CMS.Business.HostelTransport
{
    public sealed class HostelTransportService : IHostelTransportService
    {
        private readonly IHostelTransportRepository _repository;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;
        private readonly IFeeDemandIssuer? _feeDemandIssuer;

        public HostelTransportService(
            IHostelTransportRepository repository,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null,
            IFeeDemandIssuer? feeDemandIssuer = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            _repository = repository;
            _currentUser = currentUser;
            _auditService = auditService;
            _feeDemandIssuer = feeDemandIssuer;
        }

        public Task<IReadOnlyList<HostelDto>> ListHostelsAsync(bool? activeOnly = true, CancellationToken cancellationToken = default)
            => _repository.ListHostelsAsync(activeOnly, cancellationToken);

        public async Task<long> UpsertHostelAsync(UpsertHostelRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureWardenOrAdmin();
            var id = await _repository.UpsertHostelAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync(request.HostelId.HasValue ? "UPDATE" : "CREATE", "ht.Hostels", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<HostelRoomDto>> ListHostelRoomsAsync(long? hostelId = null, bool availableOnly = false, CancellationToken cancellationToken = default)
            => _repository.ListHostelRoomsAsync(hostelId, availableOnly, cancellationToken);

        public async Task<long> UpsertHostelRoomAsync(UpsertHostelRoomRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureWardenOrAdmin();
            var id = await _repository.UpsertHostelRoomAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync(request.RoomId.HasValue ? "UPDATE" : "CREATE", "ht.HostelRooms", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<HostelAllocationDto>> ListHostelAllocationsAsync(long? hostelId = null, long? academicYearId = null, long? studentId = null, string? status = null, CancellationToken cancellationToken = default)
        {
            studentId = EnforceStudentOrWardReadScope(studentId);
            return _repository.ListHostelAllocationsAsync(hostelId, academicYearId, studentId, status, cancellationToken);
        }

        public async Task<HostelAllocationResultDto> AllocateHostelBedAsync(AllocateHostelBedRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureWardenOrAdmin();
            var res = await _repository.AllocateHostelBedAsync(request, cancellationToken).ConfigureAwait(false);
            ThrowIfDomainError(res.ResultCode, res.ResultMessage);
            await TryAuditAsync("ALLOCATE_BED", "ht.HostelAllocations", res.AllocationId ?? 0, request, cancellationToken).ConfigureAwait(false);
            return res;
        }

        public async Task<int> VacateHostelBedAsync(long allocationId, CancellationToken cancellationToken = default)
        {
            EnsureWardenOrAdmin();
            var rows = await _repository.VacateHostelBedAsync(allocationId, null, cancellationToken).ConfigureAwait(false);
            if (rows == 0)
            {
                throw new KeyNotFoundException($"Active hostel allocation {allocationId} was not found.");
            }
            await TryAuditAsync("VACATE_BED", "ht.HostelAllocations", allocationId, new { allocationId }, cancellationToken).ConfigureAwait(false);
            return rows;
        }

        public Task<IReadOnlyList<HostelFeeChargeDto>> ListHostelChargesAsync(long? academicYearId = null, long? studentId = null, string? billingMonth = null, CancellationToken cancellationToken = default)
        {
            studentId = EnforceStudentOrWardReadScope(studentId);
            return _repository.ListHostelChargesAsync(academicYearId, studentId, billingMonth, cancellationToken);
        }

        public async Task<int> GenerateHostelChargesAsync(GenerateHostelChargesRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureWardenOrAdmin();
            var count = await _repository.GenerateHostelChargesAsync(request, cancellationToken).ConfigureAwait(false);

            if (count > 0 && _feeDemandIssuer != null)
            {
                var charges = await _repository.ListHostelChargesAsync(request.AcademicYearId, null, request.BillingMonth, cancellationToken).ConfigureAwait(false);
                foreach (var c in charges.Where(x => x.FeeSyncStatus == "Pending"))
                {
                    var demand = await _feeDemandIssuer.CreateDemandFromServiceAsync(
                        new ServiceFeeDemandRequest
                        {
                            StudentId = c.StudentId,
                            AcademicYearId = c.AcademicYearId,
                            SemesterNumber = 1,
                            SourceModule = "Hostel",
                            SourceRecordId = c.ChargeId,
                            FeeHeadCode = "HOSTEL-MESS",
                            Description = $"Hostel & Mess Charge ({c.BillingMonth}) - {c.HostelCode} {c.RoomNumber}",
                            AmountInr = c.TotalAmountInr,
                            DueDate = DateTime.UtcNow.Date.AddDays(10)
                        },
                        cancellationToken).ConfigureAwait(false);

                    if (demand != null && demand.DemandId > 0)
                    {
                        await _repository.MarkHostelChargeSyncedAsync(c.ChargeId, demand.DemandId, cancellationToken).ConfigureAwait(false);
                    }
                }
            }

            await TryAuditAsync("GENERATE_HOSTEL_CHARGES", "ht.HostelFeeCharges", request.AcademicYearId, new { request.BillingMonth, Count = count }, cancellationToken).ConfigureAwait(false);
            return count;
        }

        public Task<IReadOnlyList<TransportRouteDto>> ListTransportRoutesAsync(bool? activeOnly = true, CancellationToken cancellationToken = default)
            => _repository.ListTransportRoutesAsync(activeOnly, cancellationToken);

        public async Task<long> UpsertTransportRouteAsync(UpsertTransportRouteRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureWardenOrAdmin();
            var id = await _repository.UpsertTransportRouteAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync(request.RouteId.HasValue ? "UPDATE" : "CREATE", "ht.TransportRoutes", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<TransportStopDto>> ListTransportStopsAsync(long? routeId = null, CancellationToken cancellationToken = default)
            => _repository.ListTransportStopsAsync(routeId, cancellationToken);

        public async Task<long> UpsertTransportStopAsync(UpsertTransportStopRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureWardenOrAdmin();
            var id = await _repository.UpsertTransportStopAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync(request.StopId.HasValue ? "UPDATE" : "CREATE", "ht.TransportStops", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<TransportVehicleDto>> ListTransportVehiclesAsync(long? routeId = null, CancellationToken cancellationToken = default)
            => _repository.ListTransportVehiclesAsync(routeId, cancellationToken);

        public async Task<long> UpsertTransportVehicleAsync(UpsertTransportVehicleRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureWardenOrAdmin();
            var id = await _repository.UpsertTransportVehicleAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync(request.VehicleId.HasValue ? "UPDATE" : "CREATE", "ht.TransportVehicles", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<TransportAllocationDto>> ListTransportAllocationsAsync(long? routeId = null, long? academicYearId = null, long? studentId = null, string? status = null, CancellationToken cancellationToken = default)
        {
            studentId = EnforceStudentOrWardReadScope(studentId);
            return _repository.ListTransportAllocationsAsync(routeId, academicYearId, studentId, status, cancellationToken);
        }

        public async Task<TransportAllocationResultDto> AssignTransportPassAsync(AssignTransportPassRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureWardenOrAdmin();
            var res = await _repository.AssignTransportPassAsync(request, cancellationToken).ConfigureAwait(false);
            ThrowIfDomainError(res.ResultCode, res.ResultMessage);

            if (res.TransportAllocationId.HasValue && res.TermFeeInr > 0 && _feeDemandIssuer != null)
            {
                await _feeDemandIssuer.CreateDemandFromServiceAsync(
                    new ServiceFeeDemandRequest
                    {
                        StudentId = request.StudentId,
                        AcademicYearId = request.AcademicYearId,
                        SemesterNumber = 1,
                        SourceModule = "Transport",
                        SourceRecordId = res.TransportAllocationId.Value,
                        FeeHeadCode = "TRANSPORT",
                        Description = $"College Bus Pass Allocation #{res.TransportAllocationId.Value}",
                        AmountInr = res.TermFeeInr,
                        DueDate = DateTime.UtcNow.Date.AddDays(15)
                    },
                    cancellationToken).ConfigureAwait(false);
            }

            await TryAuditAsync("ASSIGN_TRANSPORT", "ht.TransportAllocations", res.TransportAllocationId ?? 0, request, cancellationToken).ConfigureAwait(false);
            return res;
        }

        public async Task<int> VacateTransportPassAsync(long transportAllocationId, CancellationToken cancellationToken = default)
        {
            EnsureWardenOrAdmin();
            var rows = await _repository.VacateTransportPassAsync(transportAllocationId, null, cancellationToken).ConfigureAwait(false);
            if (rows == 0)
            {
                throw new KeyNotFoundException($"Active transport pass {transportAllocationId} was not found.");
            }
            await TryAuditAsync("VACATE_TRANSPORT", "ht.TransportAllocations", transportAllocationId, new { transportAllocationId }, cancellationToken).ConfigureAwait(false);
            return rows;
        }

        private static void ThrowIfDomainError(int code, string message)
        {
            if (code == 0)
            {
                return;
            }
            if (code == -1)
            {
                throw new KeyNotFoundException(message);
            }
            throw new InvalidOperationException(message);
        }

        private void EnsureWardenOrAdmin()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required.");
            }

            if (!_currentUser.HasAnyRole(SecurityConstants.WARDEN, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR))
            {
                throw new UnauthorizedAccessException("Warden or Admin role is required for Hostel and Transport management.");
            }
        }

        private long? EnforceStudentOrWardReadScope(long? requestedStudentId)
        {
            if (_currentUser == null)
            {
                return requestedStudentId;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required.");
            }

            if (_currentUser.HasAnyRole(SecurityConstants.WARDEN, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.ACCOUNTANT))
            {
                return requestedStudentId;
            }

            if (_currentUser.IsInRole(SecurityConstants.STUDENT))
            {
                if (!_currentUser.StudentId.HasValue)
                {
                    throw new UnauthorizedAccessException("Student context missing.");
                }
                if (requestedStudentId.HasValue && requestedStudentId.Value != _currentUser.StudentId.Value)
                {
                    throw new UnauthorizedAccessException("Students may only view their own hostel or transport allocation.");
                }
                return _currentUser.StudentId.Value;
            }

            if (_currentUser.IsInRole(SecurityConstants.PARENT))
            {
                if (_currentUser.WardStudentIds.Count == 0)
                {
                    throw new UnauthorizedAccessException("Parent ward mapping missing.");
                }
                if (requestedStudentId.HasValue && !_currentUser.WardStudentIds.Contains(requestedStudentId.Value))
                {
                    throw new UnauthorizedAccessException("Parents may only view linked ward hostel or transport records.");
                }
                return requestedStudentId ?? _currentUser.WardStudentIds[0];
            }

            throw new UnauthorizedAccessException("Authorized role required for hostel or transport records.");
        }

        private async Task TryAuditAsync(string action, string entityName, long entityId, object payload, CancellationToken cancellationToken)
        {
            if (_auditService == null)
            {
                return;
            }

            await _auditService.WriteAsync(
                new AuditLogWriteRequest
                {
                    UserId = _currentUser?.UserId,
                    Action = action,
                    EntityName = entityName,
                    EntityId = entityId.ToString(CultureInfo.InvariantCulture),
                    NewValuesJson = JsonSerializer.Serialize(payload),
                    IpAddress = _currentUser?.IpAddress,
                    CorrelationId = _currentUser?.CorrelationId
                },
                cancellationToken).ConfigureAwait(false);
        }
    }
}
