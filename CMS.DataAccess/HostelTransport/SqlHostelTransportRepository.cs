// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET stored procedure repository for Module 11 Hostel and Transport (ht schema).

using System.Data;
using CMS.DataAccess.Core;
using CMS.Models.HostelTransport;

namespace CMS.DataAccess.HostelTransport
{
    public sealed class SqlHostelTransportRepository : IHostelTransportRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlHostelTransportRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<IReadOnlyList<HostelDto>> ListHostelsAsync(bool? activeOnly = true, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[ht].[usp_HT_Hostel_List]",
                r => new HostelDto
                {
                    HostelId = r.GetInt64(r.GetOrdinal("HostelId")),
                    HostelCode = r.GetString(r.GetOrdinal("HostelCode")),
                    HostelName = r.GetString(r.GetOrdinal("HostelName")),
                    HostelType = r.GetString(r.GetOrdinal("HostelType")),
                    WardenName = r.GetString(r.GetOrdinal("WardenName")),
                    ContactPhone = r.GetString(r.GetOrdinal("ContactPhone")),
                    MonthlyHostelFeeInr = r.GetDecimal(r.GetOrdinal("MonthlyHostelFeeInr")),
                    MonthlyMessFeeInr = r.GetDecimal(r.GetOrdinal("MonthlyMessFeeInr")),
                    IsActive = r.GetBoolean(r.GetOrdinal("IsActive")),
                    RoomCount = r.GetInt32(r.GetOrdinal("RoomCount")),
                    TotalBeds = r.GetInt32(r.GetOrdinal("TotalBeds")),
                    OccupiedBeds = r.GetInt32(r.GetOrdinal("OccupiedBeds"))
                },
                new[] { SqlParameterHelper.InputBool("@ActiveOnly", activeOnly) },
                cancellationToken);
        }

        public async Task<long> UpsertHostelAsync(UpsertHostelRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[ht].[usp_HT_Hostel_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@HostelId", request.HostelId),
                    SqlParameterHelper.InputString("@HostelCode", request.HostelCode, 24),
                    SqlParameterHelper.InputString("@HostelName", request.HostelName, 150),
                    SqlParameterHelper.InputString("@HostelType", request.HostelType, 16),
                    SqlParameterHelper.InputString("@WardenName", request.WardenName, 120),
                    SqlParameterHelper.InputString("@ContactPhone", request.ContactPhone, 20),
                    SqlParameterHelper.Input("@MonthlyHostelFeeInr", SqlDbType.Decimal, request.MonthlyHostelFeeInr),
                    SqlParameterHelper.Input("@MonthlyMessFeeInr", SqlDbType.Decimal, request.MonthlyMessFeeInr),
                    SqlParameterHelper.InputBool("@IsActive", request.IsActive)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<HostelRoomDto>> ListHostelRoomsAsync(long? hostelId = null, bool availableOnly = false, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[ht].[usp_HT_HostelRoom_List]",
                r => new HostelRoomDto
                {
                    RoomId = r.GetInt64(r.GetOrdinal("RoomId")),
                    HostelId = r.GetInt64(r.GetOrdinal("HostelId")),
                    HostelCode = r.GetString(r.GetOrdinal("HostelCode")),
                    HostelName = r.GetString(r.GetOrdinal("HostelName")),
                    BlockName = r.GetString(r.GetOrdinal("BlockName")),
                    RoomNumber = r.GetString(r.GetOrdinal("RoomNumber")),
                    FloorNumber = r.GetInt32(r.GetOrdinal("FloorNumber")),
                    RoomType = r.GetString(r.GetOrdinal("RoomType")),
                    BedCapacity = r.GetInt32(r.GetOrdinal("BedCapacity")),
                    OccupiedBeds = r.GetInt32(r.GetOrdinal("OccupiedBeds")),
                    AvailableBeds = r.GetInt32(r.GetOrdinal("AvailableBeds")),
                    IsActive = r.GetBoolean(r.GetOrdinal("IsActive"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@HostelId", hostelId),
                    SqlParameterHelper.InputBool("@AvailableOnly", availableOnly)
                },
                cancellationToken);
        }

        public async Task<long> UpsertHostelRoomAsync(UpsertHostelRoomRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[ht].[usp_HT_HostelRoom_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@RoomId", request.RoomId),
                    SqlParameterHelper.InputBigInt("@HostelId", request.HostelId),
                    SqlParameterHelper.InputString("@BlockName", request.BlockName, 40),
                    SqlParameterHelper.InputString("@RoomNumber", request.RoomNumber, 24),
                    SqlParameterHelper.InputInt("@FloorNumber", request.FloorNumber),
                    SqlParameterHelper.InputString("@RoomType", request.RoomType, 24),
                    SqlParameterHelper.InputInt("@BedCapacity", request.BedCapacity),
                    SqlParameterHelper.InputBool("@IsActive", request.IsActive)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<HostelAllocationDto>> ListHostelAllocationsAsync(long? hostelId = null, long? academicYearId = null, long? studentId = null, string? status = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[ht].[usp_HT_HostelAllocation_List]",
                r => new HostelAllocationDto
                {
                    AllocationId = r.GetInt64(r.GetOrdinal("AllocationId")),
                    RoomId = r.GetInt64(r.GetOrdinal("RoomId")),
                    HostelId = r.GetInt64(r.GetOrdinal("HostelId")),
                    HostelCode = r.GetString(r.GetOrdinal("HostelCode")),
                    HostelName = r.GetString(r.GetOrdinal("HostelName")),
                    BlockName = r.GetString(r.GetOrdinal("BlockName")),
                    RoomNumber = r.GetString(r.GetOrdinal("RoomNumber")),
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    YearCode = r.GetString(r.GetOrdinal("YearCode")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    BedLabel = r.GetString(r.GetOrdinal("BedLabel")),
                    AllocatedFromDate = r.GetDateTime(r.GetOrdinal("AllocatedFromDate")),
                    VacatedDate = r.IsDBNull(r.GetOrdinal("VacatedDate")) ? null : r.GetDateTime(r.GetOrdinal("VacatedDate")),
                    AllocationStatus = r.GetString(r.GetOrdinal("AllocationStatus")),
                    IsMessOpted = r.GetBoolean(r.GetOrdinal("IsMessOpted")),
                    MonthlyHostelFeeInr = r.GetDecimal(r.GetOrdinal("MonthlyHostelFeeInr")),
                    MonthlyMessFeeInr = r.GetDecimal(r.GetOrdinal("MonthlyMessFeeInr"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@HostelId", hostelId),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@AllocationStatus", status, 24)
                },
                cancellationToken);
        }

        public async Task<HostelAllocationResultDto> AllocateHostelBedAsync(AllocateHostelBedRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteSingleAsync(
                "[ht].[usp_HT_HostelAllocation_Allocate]",
                r => new HostelAllocationResultDto
                {
                    ResultCode = r.GetInt32(r.GetOrdinal("ResultCode")),
                    ResultMessage = r.GetString(r.GetOrdinal("ResultMessage")),
                    AllocationId = r.IsDBNull(r.GetOrdinal("AllocationId")) ? null : r.GetInt64(r.GetOrdinal("AllocationId"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@RoomId", request.RoomId),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                    SqlParameterHelper.InputBigInt("@StudentId", request.StudentId),
                    SqlParameterHelper.InputString("@EnrolmentNo", request.EnrolmentNo, 32),
                    SqlParameterHelper.InputString("@StudentName", request.StudentName, 150),
                    SqlParameterHelper.InputString("@BedLabel", request.BedLabel, 24),
                    SqlParameterHelper.Input("@AllocatedFromDate", SqlDbType.Date, request.AllocatedFromDate?.Date),
                    SqlParameterHelper.InputBool("@IsMessOpted", request.IsMessOpted)
                },
                cancellationToken).ConfigureAwait(false) ?? new HostelAllocationResultDto { ResultCode = -1, ResultMessage = "No response from hostel allocation SP." };
        }

        public async Task<int> VacateHostelBedAsync(long allocationId, DateTime? vacatedDate = null, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[ht].[usp_HT_HostelAllocation_Vacate]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@AllocationId", allocationId),
                    SqlParameterHelper.Input("@VacatedDate", SqlDbType.Date, vacatedDate?.Date)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<HostelFeeChargeDto>> ListHostelChargesAsync(long? academicYearId = null, long? studentId = null, string? billingMonth = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[ht].[usp_HT_HostelCharge_List]",
                r => new HostelFeeChargeDto
                {
                    ChargeId = r.GetInt64(r.GetOrdinal("ChargeId")),
                    AllocationId = r.GetInt64(r.GetOrdinal("AllocationId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    HostelCode = r.GetString(r.GetOrdinal("HostelCode")),
                    RoomNumber = r.GetString(r.GetOrdinal("RoomNumber")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    BillingMonth = r.GetString(r.GetOrdinal("BillingMonth")),
                    HostelFeeInr = r.GetDecimal(r.GetOrdinal("HostelFeeInr")),
                    MessFeeInr = r.GetDecimal(r.GetOrdinal("MessFeeInr")),
                    TotalAmountInr = r.GetDecimal(r.GetOrdinal("TotalAmountInr")),
                    FeeDemandId = r.IsDBNull(r.GetOrdinal("FeeDemandId")) ? null : r.GetInt64(r.GetOrdinal("FeeDemandId")),
                    FeeSyncStatus = r.GetString(r.GetOrdinal("FeeSyncStatus")),
                    CreatedAtUtc = r.GetDateTime(r.GetOrdinal("CreatedAtUtc"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@BillingMonth", billingMonth, 7)
                },
                cancellationToken);
        }

        public async Task<int> GenerateHostelChargesAsync(GenerateHostelChargesRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[ht].[usp_HT_HostelCharge_Generate]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                    SqlParameterHelper.InputString("@BillingMonth", request.BillingMonth, 7),
                    SqlParameterHelper.InputBigInt("@HostelId", request.HostelId)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<int> MarkHostelChargeSyncedAsync(long chargeId, long feeDemandId, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[ht].[usp_HT_HostelCharge_MarkSynced]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ChargeId", chargeId),
                    SqlParameterHelper.InputBigInt("@FeeDemandId", feeDemandId)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<TransportRouteDto>> ListTransportRoutesAsync(bool? activeOnly = true, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[ht].[usp_HT_TransportRoute_List]",
                r => new TransportRouteDto
                {
                    RouteId = r.GetInt64(r.GetOrdinal("RouteId")),
                    RouteCode = r.GetString(r.GetOrdinal("RouteCode")),
                    RouteName = r.GetString(r.GetOrdinal("RouteName")),
                    StartPoint = r.GetString(r.GetOrdinal("StartPoint")),
                    EndPoint = r.GetString(r.GetOrdinal("EndPoint")),
                    DefaultTermFeeInr = r.GetDecimal(r.GetOrdinal("DefaultTermFeeInr")),
                    IsActive = r.GetBoolean(r.GetOrdinal("IsActive")),
                    StopCount = r.GetInt32(r.GetOrdinal("StopCount")),
                    TotalSeats = r.GetInt32(r.GetOrdinal("TotalSeats")),
                    OccupiedSeats = r.GetInt32(r.GetOrdinal("OccupiedSeats"))
                },
                new[] { SqlParameterHelper.InputBool("@ActiveOnly", activeOnly) },
                cancellationToken);
        }

        public async Task<long> UpsertTransportRouteAsync(UpsertTransportRouteRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[ht].[usp_HT_TransportRoute_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@RouteId", request.RouteId),
                    SqlParameterHelper.InputString("@RouteCode", request.RouteCode, 24),
                    SqlParameterHelper.InputString("@RouteName", request.RouteName, 150),
                    SqlParameterHelper.InputString("@StartPoint", request.StartPoint, 120),
                    SqlParameterHelper.InputString("@EndPoint", request.EndPoint, 120),
                    SqlParameterHelper.Input("@DefaultTermFeeInr", SqlDbType.Decimal, request.DefaultTermFeeInr),
                    SqlParameterHelper.InputBool("@IsActive", request.IsActive)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<TransportStopDto>> ListTransportStopsAsync(long? routeId = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[ht].[usp_HT_TransportStop_List]",
                r => new TransportStopDto
                {
                    StopId = r.GetInt64(r.GetOrdinal("StopId")),
                    RouteId = r.GetInt64(r.GetOrdinal("RouteId")),
                    RouteCode = r.GetString(r.GetOrdinal("RouteCode")),
                    RouteName = r.GetString(r.GetOrdinal("RouteName")),
                    StopName = r.GetString(r.GetOrdinal("StopName")),
                    StopOrder = r.GetInt32(r.GetOrdinal("StopOrder")),
                    PickupTimeLabel = r.GetString(r.GetOrdinal("PickupTimeLabel")),
                    TermFeeInr = r.GetDecimal(r.GetOrdinal("TermFeeInr"))
                },
                new[] { SqlParameterHelper.InputBigInt("@RouteId", routeId) },
                cancellationToken);
        }

        public async Task<long> UpsertTransportStopAsync(UpsertTransportStopRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[ht].[usp_HT_TransportStop_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StopId", request.StopId),
                    SqlParameterHelper.InputBigInt("@RouteId", request.RouteId),
                    SqlParameterHelper.InputString("@StopName", request.StopName, 120),
                    SqlParameterHelper.InputInt("@StopOrder", request.StopOrder),
                    SqlParameterHelper.InputString("@PickupTimeLabel", request.PickupTimeLabel, 24),
                    SqlParameterHelper.Input("@TermFeeInr", SqlDbType.Decimal, request.TermFeeInr)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<TransportVehicleDto>> ListTransportVehiclesAsync(long? routeId = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[ht].[usp_HT_TransportVehicle_List]",
                r => new TransportVehicleDto
                {
                    VehicleId = r.GetInt64(r.GetOrdinal("VehicleId")),
                    RegistrationNo = r.GetString(r.GetOrdinal("RegistrationNo")),
                    RouteId = r.GetInt64(r.GetOrdinal("RouteId")),
                    RouteCode = r.GetString(r.GetOrdinal("RouteCode")),
                    RouteName = r.GetString(r.GetOrdinal("RouteName")),
                    VehicleType = r.GetString(r.GetOrdinal("VehicleType")),
                    SeatCapacity = r.GetInt32(r.GetOrdinal("SeatCapacity")),
                    OccupiedSeats = r.GetInt32(r.GetOrdinal("OccupiedSeats")),
                    AvailableSeats = r.GetInt32(r.GetOrdinal("AvailableSeats")),
                    DriverName = r.GetString(r.GetOrdinal("DriverName")),
                    DriverPhone = r.GetString(r.GetOrdinal("DriverPhone")),
                    IsActive = r.GetBoolean(r.GetOrdinal("IsActive"))
                },
                new[] { SqlParameterHelper.InputBigInt("@RouteId", routeId) },
                cancellationToken);
        }

        public async Task<long> UpsertTransportVehicleAsync(UpsertTransportVehicleRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[ht].[usp_HT_TransportVehicle_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@VehicleId", request.VehicleId),
                    SqlParameterHelper.InputString("@RegistrationNo", request.RegistrationNo, 32),
                    SqlParameterHelper.InputBigInt("@RouteId", request.RouteId),
                    SqlParameterHelper.InputString("@VehicleType", request.VehicleType, 24),
                    SqlParameterHelper.InputInt("@SeatCapacity", request.SeatCapacity),
                    SqlParameterHelper.InputString("@DriverName", request.DriverName, 120),
                    SqlParameterHelper.InputString("@DriverPhone", request.DriverPhone, 20),
                    SqlParameterHelper.InputBool("@IsActive", request.IsActive)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<TransportAllocationDto>> ListTransportAllocationsAsync(long? routeId = null, long? academicYearId = null, long? studentId = null, string? status = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[ht].[usp_HT_TransportAllocation_List]",
                r => new TransportAllocationDto
                {
                    TransportAllocationId = r.GetInt64(r.GetOrdinal("TransportAllocationId")),
                    RouteId = r.GetInt64(r.GetOrdinal("RouteId")),
                    RouteCode = r.GetString(r.GetOrdinal("RouteCode")),
                    RouteName = r.GetString(r.GetOrdinal("RouteName")),
                    StopId = r.GetInt64(r.GetOrdinal("StopId")),
                    StopName = r.GetString(r.GetOrdinal("StopName")),
                    PickupTimeLabel = r.GetString(r.GetOrdinal("PickupTimeLabel")),
                    VehicleId = r.GetInt64(r.GetOrdinal("VehicleId")),
                    VehicleRegistrationNo = r.GetString(r.GetOrdinal("VehicleRegistrationNo")),
                    DriverName = r.GetString(r.GetOrdinal("DriverName")),
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    YearCode = r.GetString(r.GetOrdinal("YearCode")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    PassNumber = r.GetString(r.GetOrdinal("PassNumber")),
                    TermFeeInr = r.GetDecimal(r.GetOrdinal("TermFeeInr")),
                    FeeDemandId = r.IsDBNull(r.GetOrdinal("FeeDemandId")) ? null : r.GetInt64(r.GetOrdinal("FeeDemandId")),
                    FeeSyncStatus = r.GetString(r.GetOrdinal("FeeSyncStatus")),
                    AllocatedFromDate = r.GetDateTime(r.GetOrdinal("AllocatedFromDate")),
                    VacatedDate = r.IsDBNull(r.GetOrdinal("VacatedDate")) ? null : r.GetDateTime(r.GetOrdinal("VacatedDate")),
                    AllocationStatus = r.GetString(r.GetOrdinal("AllocationStatus"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@RouteId", routeId),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@AllocationStatus", status, 24)
                },
                cancellationToken);
        }

        public async Task<TransportAllocationResultDto> AssignTransportPassAsync(AssignTransportPassRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteSingleAsync(
                "[ht].[usp_HT_TransportAllocation_Assign]",
                r => new TransportAllocationResultDto
                {
                    ResultCode = r.GetInt32(r.GetOrdinal("ResultCode")),
                    ResultMessage = r.GetString(r.GetOrdinal("ResultMessage")),
                    TransportAllocationId = r.IsDBNull(r.GetOrdinal("TransportAllocationId")) ? null : r.GetInt64(r.GetOrdinal("TransportAllocationId")),
                    TermFeeInr = r.GetDecimal(r.GetOrdinal("TermFeeInr"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@RouteId", request.RouteId),
                    SqlParameterHelper.InputBigInt("@StopId", request.StopId),
                    SqlParameterHelper.InputBigInt("@VehicleId", request.VehicleId),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                    SqlParameterHelper.InputBigInt("@StudentId", request.StudentId),
                    SqlParameterHelper.InputString("@EnrolmentNo", request.EnrolmentNo, 32),
                    SqlParameterHelper.InputString("@StudentName", request.StudentName, 150),
                    SqlParameterHelper.Input("@AllocatedFromDate", SqlDbType.Date, request.AllocatedFromDate?.Date)
                },
                cancellationToken).ConfigureAwait(false) ?? new TransportAllocationResultDto { ResultCode = -1, ResultMessage = "No response from transport assign SP." };
        }

        public async Task<int> VacateTransportPassAsync(long transportAllocationId, DateTime? vacatedDate = null, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[ht].[usp_HT_TransportAllocation_Vacate]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@TransportAllocationId", transportAllocationId),
                    SqlParameterHelper.Input("@VacatedDate", SqlDbType.Date, vacatedDate?.Date)
                },
                cancellationToken).ConfigureAwait(false);
        }
    }
}
