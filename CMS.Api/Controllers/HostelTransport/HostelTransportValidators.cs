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
