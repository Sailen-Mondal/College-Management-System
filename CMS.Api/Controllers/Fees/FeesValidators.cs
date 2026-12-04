// Author: Anushka
// Date: 2026-12-03
// Purpose: FluentValidation rules for Module 09 Fees and Finance API payloads.

using CMS.Models.Fees;
using FluentValidation;

namespace CMS.Api.Controllers.Fees
{
    public sealed class UpsertFeeStructureValidator : AbstractValidator<UpsertFeeStructureRequest>
    {
        public UpsertFeeStructureValidator()
        {
            RuleFor(x => x.AcademicYearId).GreaterThan(0);
            RuleFor(x => x.ProgramId).GreaterThan(0);
            RuleFor(x => x.SemesterNumber).InclusiveBetween(1, 12);
            RuleFor(x => x.FeeHeadCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.FeeHeadName).NotEmpty().MaximumLength(150);
            RuleFor(x => x.AmountInr).GreaterThan(0m);
        }
    }

    public sealed class RecordFeePaymentValidator : AbstractValidator<RecordFeePaymentRequest>
    {
        public RecordFeePaymentValidator()
        {
            RuleFor(x => x.DemandId).GreaterThan(0);
            RuleFor(x => x.AmountInr).GreaterThan(0m);
            RuleFor(x => x.PaymentMode).NotEmpty().Must(m => FeeConstants.PaymentModes.Contains(m, StringComparer.OrdinalIgnoreCase));
        }
    }
}
