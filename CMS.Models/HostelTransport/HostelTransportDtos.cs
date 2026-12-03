// Author: Anushka
// Date: 2026-12-03
// Purpose: Pure dependency-free DTOs and constants for Module 11 Hostel and Transport (FR-HST-01..02, FR-TRN-01..02).

using System;

namespace CMS.Models.HostelTransport
{
    public static class HostelTransportConstants
    {
        public static readonly string[] HostelTypes = { "Boys", "Girls", "CoEd" };
        public static readonly string[] RoomTypes = { "Single", "Double", "Triple", "Dorm" };
        public static readonly string[] VehicleTypes = { "Bus", "Van" };
    }

    public sealed class HostelDto
    {
        public long HostelId { get; set; }
        public string HostelCode { get; set; } = string.Empty;
        public string HostelName { get; set; } = string.Empty;
        public string HostelType { get; set; } = "Boys";
        public string WardenName { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
        public decimal MonthlyHostelFeeInr { get; set; }
        public decimal MonthlyMessFeeInr { get; set; }
        public bool IsActive { get; set; }
        public int RoomCount { get; set; }
        public int TotalBeds { get; set; }
        public int OccupiedBeds { get; set; }
    }

    public sealed class UpsertHostelRequest
    {
        public long? HostelId { get; set; }
        public string HostelCode { get; set; } = string.Empty;
        public string HostelName { get; set; } = string.Empty;
        public string HostelType { get; set; } = "Boys";
        public string WardenName { get; set; } = string.Empty;
        public string ContactPhone { get; set; } = string.Empty;
        public decimal MonthlyHostelFeeInr { get; set; } = 4500.00m;
        public decimal MonthlyMessFeeInr { get; set; } = 3200.00m;
        public bool IsActive { get; set; } = true;
    }

    public sealed class HostelRoomDto
    {
        public long RoomId { get; set; }
        public long HostelId { get; set; }
        public string HostelCode { get; set; } = string.Empty;
        public string HostelName { get; set; } = string.Empty;
        public string BlockName { get; set; } = string.Empty;
        public string RoomNumber { get; set; } = string.Empty;
        public int FloorNumber { get; set; }
        public string RoomType { get; set; } = "Double";
        public int BedCapacity { get; set; }
        public int OccupiedBeds { get; set; }
        public int AvailableBeds { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class UpsertHostelRoomRequest
    {
        public long? RoomId { get; set; }
        public long HostelId { get; set; }
        public string BlockName { get; set; } = "Block A";
        public string RoomNumber { get; set; } = string.Empty;
        public int FloorNumber { get; set; } = 1;
        public string RoomType { get; set; } = "Double";
        public int BedCapacity { get; set; } = 2;
        public bool IsActive { get; set; } = true;
    }

    public sealed class HostelAllocationDto
    {
        public long AllocationId { get; set; }
        public long RoomId { get; set; }
        public long HostelId { get; set; }
        public string HostelCode { get; set; } = string.Empty;
        public string HostelName { get; set; } = string.Empty;
        public string BlockName { get; set; } = string.Empty;
        public string RoomNumber { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string BedLabel { get; set; } = string.Empty;
        public DateTime AllocatedFromDate { get; set; }
        public DateTime? VacatedDate { get; set; }
        public string AllocationStatus { get; set; } = "Active";
        public bool IsMessOpted { get; set; }
        public decimal MonthlyHostelFeeInr { get; set; }
        public decimal MonthlyMessFeeInr { get; set; }
    }

    public sealed class AllocateHostelBedRequest
    {
        public long RoomId { get; set; }
        public long AcademicYearId { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string BedLabel { get; set; } = "Bed-1";
        public DateTime? AllocatedFromDate { get; set; }
        public bool IsMessOpted { get; set; } = true;
    }

    public sealed class HostelAllocationResultDto
    {
        public int ResultCode { get; set; }
        public string ResultMessage { get; set; } = string.Empty;
        public long? AllocationId { get; set; }
    }

    public sealed class HostelFeeChargeDto
    {
        public long ChargeId { get; set; }
        public long AllocationId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string HostelCode { get; set; } = string.Empty;
        public string RoomNumber { get; set; } = string.Empty;
        public long StudentId { get; set; }
        public long AcademicYearId { get; set; }
        public string BillingMonth { get; set; } = string.Empty;
        public decimal HostelFeeInr { get; set; }
        public decimal MessFeeInr { get; set; }
        public decimal TotalAmountInr { get; set; }
        public long? FeeDemandId { get; set; }
        public string FeeSyncStatus { get; set; } = "Pending";
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class GenerateHostelChargesRequest
    {
        public long AcademicYearId { get; set; }
        public string BillingMonth { get; set; } = string.Empty;
        public long? HostelId { get; set; }
    }

    public sealed class TransportRouteDto
    {
        public long RouteId { get; set; }
        public string RouteCode { get; set; } = string.Empty;
        public string RouteName { get; set; } = string.Empty;
        public string StartPoint { get; set; } = string.Empty;
        public string EndPoint { get; set; } = string.Empty;
        public decimal DefaultTermFeeInr { get; set; }
        public bool IsActive { get; set; }
        public int StopCount { get; set; }
        public int TotalSeats { get; set; }
        public int OccupiedSeats { get; set; }
    }

    public sealed class UpsertTransportRouteRequest
    {
        public long? RouteId { get; set; }
        public string RouteCode { get; set; } = string.Empty;
        public string RouteName { get; set; } = string.Empty;
        public string StartPoint { get; set; } = string.Empty;
        public string EndPoint { get; set; } = "Campus Main Gate";
        public decimal DefaultTermFeeInr { get; set; } = 12000.00m;
        public bool IsActive { get; set; } = true;
    }

    public sealed class TransportStopDto
    {
        public long StopId { get; set; }
        public long RouteId { get; set; }
        public string RouteCode { get; set; } = string.Empty;
        public string RouteName { get; set; } = string.Empty;
        public string StopName { get; set; } = string.Empty;
        public int StopOrder { get; set; }
        public string PickupTimeLabel { get; set; } = string.Empty;
        public decimal TermFeeInr { get; set; }
    }

    public sealed class UpsertTransportStopRequest
    {
        public long? StopId { get; set; }
        public long RouteId { get; set; }
        public string StopName { get; set; } = string.Empty;
        public int StopOrder { get; set; } = 1;
        public string PickupTimeLabel { get; set; } = "08:00 AM";
        public decimal TermFeeInr { get; set; } = 10000.00m;
    }

    public sealed class TransportVehicleDto
    {
        public long VehicleId { get; set; }
        public string RegistrationNo { get; set; } = string.Empty;
        public long RouteId { get; set; }
        public string RouteCode { get; set; } = string.Empty;
        public string RouteName { get; set; } = string.Empty;
        public string VehicleType { get; set; } = "Bus";
        public int SeatCapacity { get; set; }
        public int OccupiedSeats { get; set; }
        public int AvailableSeats { get; set; }
        public string DriverName { get; set; } = string.Empty;
        public string DriverPhone { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    public sealed class UpsertTransportVehicleRequest
    {
        public long? VehicleId { get; set; }
        public string RegistrationNo { get; set; } = string.Empty;
        public long RouteId { get; set; }
        public string VehicleType { get; set; } = "Bus";
        public int SeatCapacity { get; set; } = 42;
        public string DriverName { get; set; } = string.Empty;
        public string DriverPhone { get; set; } = string.Empty;
        public bool IsActive { get; set; } = true;
    }

    public sealed class TransportAllocationDto
    {
        public long TransportAllocationId { get; set; }
        public long RouteId { get; set; }
        public string RouteCode { get; set; } = string.Empty;
        public string RouteName { get; set; } = string.Empty;
        public long StopId { get; set; }
        public string StopName { get; set; } = string.Empty;
        public string PickupTimeLabel { get; set; } = string.Empty;
        public long VehicleId { get; set; }
        public string VehicleRegistrationNo { get; set; } = string.Empty;
        public string DriverName { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string PassNumber { get; set; } = string.Empty;
        public decimal TermFeeInr { get; set; }
        public long? FeeDemandId { get; set; }
        public string FeeSyncStatus { get; set; } = "Pending";
        public DateTime AllocatedFromDate { get; set; }
        public DateTime? VacatedDate { get; set; }
        public string AllocationStatus { get; set; } = "Active";
    }

    public sealed class AssignTransportPassRequest
    {
        public long RouteId { get; set; }
        public long StopId { get; set; }
        public long VehicleId { get; set; }
        public long AcademicYearId { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public DateTime? AllocatedFromDate { get; set; }
    }

    public sealed class TransportAllocationResultDto
    {
        public int ResultCode { get; set; }
        public string ResultMessage { get; set; } = string.Empty;
        public long? TransportAllocationId { get; set; }
        public decimal TermFeeInr { get; set; }
    }
}
