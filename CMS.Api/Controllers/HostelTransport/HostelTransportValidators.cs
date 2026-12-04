// Author: Anushka
// Date: 2026-12-03
// Purpose: FluentValidation rules for Module 11 Hostel and Transport API payloads.

using CMS.Models.HostelTransport;
using FluentValidation;

namespace CMS.Api.Controllers.HostelTransport
{
    public sealed class UpsertHostelValidator : AbstractValidator<UpsertHostelRequest>
    {
        public UpsertHostelValidator()
        {
            RuleFor(x => x.HostelCode).NotEmpty().MaximumLength(24);
            RuleFor(x => x.HostelName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.HostelType).NotEmpty().Must(t => HostelTransportConstants.HostelTypes.Contains(t, StringComparer.OrdinalIgnoreCase));
            RuleFor(x => x.MonthlyHostelFeeInr).GreaterThanOrEqualTo(0m);
            RuleFor(x => x.MonthlyMessFeeInr).GreaterThanOrEqualTo(0m);
        }
    }

    public sealed class UpsertHostelRoomValidator : AbstractValidator<UpsertHostelRoomRequest>
    {
        public UpsertHostelRoomValidator()
        {
            RuleFor(x => x.HostelId).GreaterThan(0);
            RuleFor(x => x.BlockName).NotEmpty().MaximumLength(40);
            RuleFor(x => x.RoomNumber).NotEmpty().MaximumLength(24);
            RuleFor(x => x.FloorNumber).InclusiveBetween(0, 50);
            RuleFor(x => x.RoomType).NotEmpty().Must(t => HostelTransportConstants.RoomTypes.Contains(t, StringComparer.OrdinalIgnoreCase));
            RuleFor(x => x.BedCapacity).InclusiveBetween(1, 20);
        }
    }

    public sealed class UpsertTransportRouteValidator : AbstractValidator<UpsertTransportRouteRequest>
    {
        public UpsertTransportRouteValidator()
        {
            RuleFor(x => x.RouteCode).NotEmpty().MaximumLength(24);
            RuleFor(x => x.RouteName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.StartPoint).NotEmpty().MaximumLength(150);
            RuleFor(x => x.EndPoint).NotEmpty().MaximumLength(150);
            RuleFor(x => x.DefaultTermFeeInr).GreaterThanOrEqualTo(0m);
        }
    }

    public sealed class UpsertTransportStopValidator : AbstractValidator<UpsertTransportStopRequest>
    {
        public UpsertTransportStopValidator()
        {
            RuleFor(x => x.RouteId).GreaterThan(0);
            RuleFor(x => x.StopName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.StopOrder).InclusiveBetween(1, 200);
            RuleFor(x => x.PickupTimeLabel).NotEmpty().MaximumLength(32);
            RuleFor(x => x.TermFeeInr).GreaterThanOrEqualTo(0m);
        }
    }

    public sealed class UpsertTransportVehicleValidator : AbstractValidator<UpsertTransportVehicleRequest>
    {
        public UpsertTransportVehicleValidator()
        {
            RuleFor(x => x.RegistrationNo).NotEmpty().MaximumLength(32);
            RuleFor(x => x.RouteId).GreaterThan(0);
            RuleFor(x => x.VehicleType).NotEmpty().Must(t => HostelTransportConstants.VehicleTypes.Contains(t, StringComparer.OrdinalIgnoreCase));
            RuleFor(x => x.SeatCapacity).InclusiveBetween(1, 100);
            RuleFor(x => x.DriverName).NotEmpty().MaximumLength(120);
            RuleFor(x => x.DriverPhone).NotEmpty().MaximumLength(24);
        }
    }

    public sealed class AllocateHostelBedValidator : AbstractValidator<AllocateHostelBedRequest>
    {
        public AllocateHostelBedValidator()
        {
            RuleFor(x => x.RoomId).GreaterThan(0);
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.StudentId).GreaterThan(0);
            RuleFor(x => x.EnrolmentNo).NotEmpty().MaximumLength(32);
            RuleFor(x => x.StudentName).NotEmpty().MaximumLength(150);
        }
    }

    public sealed class GenerateHostelChargesValidator : AbstractValidator<GenerateHostelChargesRequest>
    {
        public GenerateHostelChargesValidator()
        {
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.BillingMonth).NotEmpty().Matches("^\\d{4}-\\d{2}$");
        }
    }

    public sealed class AssignTransportPassValidator : AbstractValidator<AssignTransportPassRequest>
    {
        public AssignTransportPassValidator()
        {
            RuleFor(x => x.RouteId).GreaterThan(0);
            RuleFor(x => x.StopId).GreaterThan(0);
            RuleFor(x => x.VehicleId).GreaterThan(0);
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.StudentId).GreaterThan(0);
            RuleFor(x => x.EnrolmentNo).NotEmpty().MaximumLength(32);
            RuleFor(x => x.StudentName).NotEmpty().MaximumLength(150);
        }
    }
}
