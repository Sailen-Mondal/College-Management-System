// Author: Anushka
// Date: 2026-12-03
// Purpose: Pure dependency-free DTOs and constants for Module 10 Library (FR-LIB-01..04).

using System;
using System.Collections.Generic;

namespace CMS.Models.Library
{
    public static class LibraryConstants
    {
        public static readonly string[] MemberTypes = { "Student", "Faculty", "Staff" };
        public static readonly string[] CopyConditions = { "New", "Good", "Fair", "Damaged" };
        public static readonly string[] CopyStatuses = { "Available", "Issued", "Reserved", "Lost", "Damaged", "Retired" };
        public static readonly string[] FineStatuses = { "Pending", "Paid", "Waived" };
    }

    public sealed class BookCatalogDto
    {
        public long BookId { get; set; }
        public string ISBN13 { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Authors { get; set; } = string.Empty;
        public string? Publisher { get; set; }
        public int? PublicationYear { get; set; }
        public string Category { get; set; } = string.Empty;
        public long? DepartmentId { get; set; }
        public string? DepartmentCode { get; set; }
        public string ShelfLocation { get; set; } = string.Empty;
        public decimal ReplacementCostInr { get; set; }
        public bool IsActive { get; set; }
        public int TotalCopies { get; set; }
        public int AvailableCopies { get; set; }
        public int IssuedCopies { get; set; }
        public int ActiveReservations { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertBookRequest
    {
        public long? BookId { get; set; }
        public string ISBN13 { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Authors { get; set; } = string.Empty;
        public string? Publisher { get; set; }
        public int? PublicationYear { get; set; }
        public string Category { get; set; } = "General";
        public long? DepartmentId { get; set; }
        public string ShelfLocation { get; set; } = "GEN-RACK-01";
        public decimal ReplacementCostInr { get; set; } = 500.00m;
        public bool IsActive { get; set; } = true;
    }

    public sealed class BookCopyDto
    {
        public long CopyId { get; set; }
        public long BookId { get; set; }
        public string ISBN13 { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public string Authors { get; set; } = string.Empty;
        public string Barcode { get; set; } = string.Empty;
        public string AccessionNo { get; set; } = string.Empty;
        public string ConditionStatus { get; set; } = "Good";
        public string CopyStatus { get; set; } = "Available";
        public DateTime? AcquiredDate { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertBookCopyRequest
    {
        public long? CopyId { get; set; }
        public long BookId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public string AccessionNo { get; set; } = string.Empty;
        public string ConditionStatus { get; set; } = "Good";
        public string CopyStatus { get; set; } = "Available";
        public DateTime? AcquiredDate { get; set; }
    }

    public sealed class BorrowingPolicyDto
    {
        public long PolicyId { get; set; }
        public string MemberType { get; set; } = "Student";
        public int MaxBooksAllowed { get; set; }
        public int LoanDays { get; set; }
        public int MaxRenewals { get; set; }
        public decimal FinePerDayInr { get; set; }
        public int GraceDays { get; set; }
        public bool IsActive { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
    }

    public sealed class UpsertBorrowingPolicyRequest
    {
        public string MemberType { get; set; } = "Student";
        public int MaxBooksAllowed { get; set; } = 4;
        public int LoanDays { get; set; } = 14;
        public int MaxRenewals { get; set; } = 1;
        public decimal FinePerDayInr { get; set; } = 5.00m;
        public int GraceDays { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class LibraryMemberDto
    {
        public long MemberId { get; set; }
        public string MemberCode { get; set; } = string.Empty;
        public string MemberType { get; set; } = "Student";
        public long? StudentId { get; set; }
        public long? FacultyId { get; set; }
        public long? UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Mobile { get; set; }
        public long? DepartmentId { get; set; }
        public string? DepartmentCode { get; set; }
        public bool IsBlocked { get; set; }
        public string? BlockReason { get; set; }
        public bool IsActive { get; set; }
        public int ActiveLoanCount { get; set; }
        public decimal PendingFineInr { get; set; }
    }

    public sealed class UpsertLibraryMemberRequest
    {
        public long? MemberId { get; set; }
        public string MemberCode { get; set; } = string.Empty;
        public string MemberType { get; set; } = "Student";
        public long? StudentId { get; set; }
        public long? FacultyId { get; set; }
        public long? UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? Mobile { get; set; }
        public long? DepartmentId { get; set; }
        public bool IsBlocked { get; set; }
        public string? BlockReason { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public sealed class BookLoanDto
    {
        public long LoanId { get; set; }
        public long CopyId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public long BookId { get; set; }
        public string ISBN13 { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public long MemberId { get; set; }
        public string MemberCode { get; set; } = string.Empty;
        public string MemberType { get; set; } = string.Empty;
        public long? StudentId { get; set; }
        public long? FacultyId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public DateTime IssuedAtUtc { get; set; }
        public DateTime DueDateUtc { get; set; }
        public DateTime? ReturnedAtUtc { get; set; }
        public int RenewalCount { get; set; }
        public string LoanStatus { get; set; } = "Active";
        public string? Remarks { get; set; }
        public bool IsOverdue { get; set; }
    }

    public sealed class IssueBookRequest
    {
        public long MemberId { get; set; }
        public long? CopyId { get; set; }
        public string? Barcode { get; set; }
        public string? Remarks { get; set; }
    }

    public sealed class IssueBookResultDto
    {
        public int ResultCode { get; set; }
        public string ResultMessage { get; set; } = string.Empty;
        public long? LoanId { get; set; }
        public DateTime? DueDateUtc { get; set; }
        public string? BookTitle { get; set; }
    }

    public sealed class ReturnBookRequest
    {
        public bool IsLost { get; set; }
        public string? ConditionStatus { get; set; }
        public DateTime? ReturnedAtUtc { get; set; }
        public string? Remarks { get; set; }
    }

    public sealed class ReturnBookResultDto
    {
        public int ResultCode { get; set; }
        public string ResultMessage { get; set; } = string.Empty;
        public long? FineId { get; set; }
        public decimal FineAmountInr { get; set; }
        public long? PromotedReservationId { get; set; }
        public string? PromotedEmail { get; set; }
        public string? PromotedMobile { get; set; }
        public string? BookTitle { get; set; }
    }

    public sealed class RenewLoanResultDto
    {
        public int ResultCode { get; set; }
        public string ResultMessage { get; set; } = string.Empty;
        public DateTime? NewDueDateUtc { get; set; }
        public int RenewalCount { get; set; }
    }

    public sealed class BookReservationDto
    {
        public long ReservationId { get; set; }
        public long BookId { get; set; }
        public string ISBN13 { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public long MemberId { get; set; }
        public string MemberCode { get; set; } = string.Empty;
        public long? StudentId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public DateTime ReservedAtUtc { get; set; }
        public DateTime? ReadyAtUtc { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
        public string Status { get; set; } = "Pending";
    }

    public sealed class CreateReservationRequest
    {
        public long BookId { get; set; }
        public long MemberId { get; set; }
    }

    public sealed class ReservationResultDto
    {
        public int ResultCode { get; set; }
        public string ResultMessage { get; set; } = string.Empty;
        public long? ReservationId { get; set; }
    }

    public sealed class LibraryFineDto
    {
        public long FineId { get; set; }
        public long LoanId { get; set; }
        public long CopyId { get; set; }
        public string Barcode { get; set; } = string.Empty;
        public string BookTitle { get; set; } = string.Empty;
        public long MemberId { get; set; }
        public string MemberCode { get; set; } = string.Empty;
        public long? StudentId { get; set; }
        public string MemberName { get; set; } = string.Empty;
        public string FineType { get; set; } = "Overdue";
        public decimal FineAmountInr { get; set; }
        public string FineStatus { get; set; } = "Pending";
        public long? FeeDemandId { get; set; }
        public string FeeSyncStatus { get; set; } = "Pending";
        public long? WaivedByUserId { get; set; }
        public string? WaiveReason { get; set; }
        public DateTime? PaidAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class UpdateLibraryFineStatusRequest
    {
        public string FineStatus { get; set; } = "Paid";
        public string? WaiveReason { get; set; }
        public long? FeeDemandId { get; set; }
        public string? FeeSyncStatus { get; set; }
    }
}
