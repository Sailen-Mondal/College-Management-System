// Author: Anushka
// Date: 2026-12-03
// Purpose: FluentValidation rules for Module 10 Library API payloads.

using CMS.Models.Library;
using FluentValidation;

namespace CMS.Api.Controllers.Library
{
    public sealed class UpsertBookValidator : AbstractValidator<UpsertBookRequest>
    {
        public UpsertBookValidator()
        {
            RuleFor(x => x.ISBN13).NotEmpty().MaximumLength(20);
            RuleFor(x => x.Title).NotEmpty().MaximumLength(250);
            RuleFor(x => x.Authors).NotEmpty().MaximumLength(250);
            RuleFor(x => x.Category).NotEmpty().MaximumLength(80);
            RuleFor(x => x.ShelfLocation).NotEmpty().MaximumLength(64);
            RuleFor(x => x.ReplacementCostInr).GreaterThan(0m);
        }
    }

    public sealed class UpsertBookCopyValidator : AbstractValidator<UpsertBookCopyRequest>
    {
        public UpsertBookCopyValidator()
        {
            RuleFor(x => x.BookId).GreaterThan(0);
            RuleFor(x => x.Barcode).NotEmpty().MaximumLength(48);
            RuleFor(x => x.AccessionNo).NotEmpty().MaximumLength(48);
        }
    }

    public sealed class UpsertBorrowingPolicyValidator : AbstractValidator<UpsertBorrowingPolicyRequest>
    {
        public UpsertBorrowingPolicyValidator()
        {
            RuleFor(x => x.MemberType).NotEmpty().Must(m => LibraryConstants.MemberTypes.Contains(m, StringComparer.OrdinalIgnoreCase));
            RuleFor(x => x.MaxBooksAllowed).InclusiveBetween(1, 50);
            RuleFor(x => x.LoanDays).InclusiveBetween(1, 365);
            RuleFor(x => x.MaxRenewals).InclusiveBetween(0, 10);
            RuleFor(x => x.FinePerDayInr).GreaterThanOrEqualTo(0m);
            RuleFor(x => x.GraceDays).InclusiveBetween(0, 30);
        }
    }

    public sealed class UpsertLibraryMemberValidator : AbstractValidator<UpsertLibraryMemberRequest>
    {
        public UpsertLibraryMemberValidator()
        {
            RuleFor(x => x.MemberCode).NotEmpty().MaximumLength(32);
            RuleFor(x => x.MemberType).NotEmpty().Must(m => LibraryConstants.MemberTypes.Contains(m, StringComparer.OrdinalIgnoreCase));
            RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        }
    }

    public sealed class IssueBookValidator : AbstractValidator<IssueBookRequest>
    {
        public IssueBookValidator()
        {
            RuleFor(x => x.MemberId).GreaterThan(0);
            RuleFor(x => x).Must(x => x.CopyId.HasValue || !string.IsNullOrWhiteSpace(x.Barcode))
                .WithMessage("Either CopyId or Barcode must be provided.");
        }
    }

    public sealed class CreateReservationValidator : AbstractValidator<CreateReservationRequest>
    {
        public CreateReservationValidator()
        {
            RuleFor(x => x.BookId).GreaterThan(0);
        }
    }
}
