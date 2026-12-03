// Author: Anushka
// Date: 2026-12-03
// Purpose: Pure dependency-free DTOs and constants for Module 09 Fees and Finance (FR-FEE-01..08).

using System;

namespace CMS.Models.Fees
{
    public static class FeeConstants
    {
        public static readonly string[] FeeCategories = { "Tuition", "Exam", "Hostel", "Transport", "Library", "Misc" };
        public static readonly string[] PaymentModes = { "Online", "Cash", "Cheque", "DD" };
        public static readonly string[] ChequeStates = { "Cleared", "Bounced" };
        public static readonly string[] ApprovalDecisions = { "Approved", "Rejected" };
    }

    public sealed class FeeStructureDto
    {
        public long StructureId { get; set; }
        public long AcademicYearId { get; set; }
        public string YearCode { get; set; } = string.Empty;
        public long ProgramId { get; set; }
        public string ProgramCode { get; set; } = string.Empty;
        public int SemesterNumber { get; set; }
        public string FeeCategory { get; set; } = "Tuition";
        public string FeeHeadCode { get; set; } = string.Empty;
        public string FeeHeadName { get; set; } = string.Empty;
        public decimal AmountInr { get; set; }
        public int InstallmentsAllowed { get; set; }
        public DateTime DueDate { get; set; }
        public decimal LateFinePerDayInr { get; set; }
        public bool IsActive { get; set; }
    }

    public sealed class UpsertFeeStructureRequest
    {
        public long? StructureId { get; set; }
        public long AcademicYearId { get; set; }
        public long ProgramId { get; set; }
        public int SemesterNumber { get; set; } = 1;
        public string FeeCategory { get; set; } = "Tuition";
        public string FeeHeadCode { get; set; } = string.Empty;
        public string FeeHeadName { get; set; } = string.Empty;
        public decimal AmountInr { get; set; }
        public int InstallmentsAllowed { get; set; } = 1;
        public DateTime DueDate { get; set; }
        public decimal LateFinePerDayInr { get; set; } = 25.00m;
        public bool IsActive { get; set; } = true;
    }

    public sealed class StudentFeeDemandDto
    {
        public long DemandId { get; set; }
        public string DemandNo { get; set; } = string.Empty;
        public long AcademicYearId { get; set; }
        public int SemesterNumber { get; set; }
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string FeeCategory { get; set; } = string.Empty;
        public string FeeHeadCode { get; set; } = string.Empty;
        public string SourceModule { get; set; } = "Structure";
        public long? SourceRecordId { get; set; }
        public string Description { get; set; } = string.Empty;
        public decimal AmountInr { get; set; }
        public decimal ConcessionAmountInr { get; set; }
        public decimal PaidAmountInr { get; set; }
        public decimal BalanceInr { get; set; }
        public DateTime DueDate { get; set; }
        public string DemandStatus { get; set; } = "Pending";
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class GenerateTermDemandsRequest
    {
        public long AcademicYearId { get; set; }
        public long ProgramId { get; set; }
        public int SemesterNumber { get; set; } = 1;
    }

    public sealed class FeeConcessionDto
    {
        public long ConcessionId { get; set; }
        public long DemandId { get; set; }
        public string DemandNo { get; set; } = string.Empty;
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public string ConcessionType { get; set; } = string.Empty;
        public decimal AmountInr { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public long? ReviewedByUserId { get; set; }
        public DateTime? ReviewedAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class CreateConcessionRequest
    {
        public long DemandId { get; set; }
        public string ConcessionType { get; set; } = "Scholarship";
        public decimal AmountInr { get; set; }
        public string Reason { get; set; } = string.Empty;
    }

    public sealed class ReviewConcessionRequest
    {
        public string Status { get; set; } = "Approved";
    }

    public sealed class FeePaymentDto
    {
        public long PaymentId { get; set; }
        public string ReceiptNo { get; set; } = string.Empty;
        public long DemandId { get; set; }
        public string DemandNo { get; set; } = string.Empty;
        public string FeeHeadCode { get; set; } = string.Empty;
        public string FeeCategory { get; set; } = string.Empty;
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public decimal AmountInr { get; set; }
        public string PaymentMode { get; set; } = "Cash";
        public string? GatewayOrderId { get; set; }
        public string? GatewayPaymentId { get; set; }
        public string? InstrumentNo { get; set; }
        public string? BankName { get; set; }
        public string ClearanceStatus { get; set; } = "Cleared";
        public decimal BouncePenaltyInr { get; set; }
        public DateTime PaidAtUtc { get; set; }
        public string? Remarks { get; set; }
    }

    public sealed class RecordFeePaymentRequest
    {
        public long DemandId { get; set; }
        public decimal AmountInr { get; set; }
        public string PaymentMode { get; set; } = "Cash";
        public string? GatewayOrderId { get; set; }
        public string? GatewayPaymentId { get; set; }
        public string? InstrumentNo { get; set; }
        public string? BankName { get; set; }
        public string? Remarks { get; set; }
    }

    public sealed class RecordFeePaymentResultDto
    {
        public int ResultCode { get; set; }
        public string ResultMessage { get; set; } = string.Empty;
        public long? PaymentId { get; set; }
        public string? ReceiptNo { get; set; }
    }

    public sealed class UpdateChequeStatusRequest
    {
        public string ClearanceStatus { get; set; } = "Cleared";
        public decimal BouncePenaltyInr { get; set; } = 500.00m;
    }

    public sealed class PaymentWebhookPayload
    {
        public string EventId { get; set; } = string.Empty;
        public string GatewayName { get; set; } = "Razorpay";
        public long DemandId { get; set; }
        public decimal AmountInr { get; set; }
        public string OrderId { get; set; } = string.Empty;
        public string PaymentId { get; set; } = string.Empty;
    }

    public sealed class WebhookProcessResultDto
    {
        public int IsDuplicate { get; set; }
        public long? PaymentId { get; set; }
        public string? ReceiptNo { get; set; }
    }

    public sealed class FeeRefundDto
    {
        public long RefundId { get; set; }
        public long PaymentId { get; set; }
        public string ReceiptNo { get; set; } = string.Empty;
        public long StudentId { get; set; }
        public string EnrolmentNo { get; set; } = string.Empty;
        public string StudentName { get; set; } = string.Empty;
        public decimal AmountInr { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Pending";
        public long? ReviewedByUserId { get; set; }
        public DateTime? ReviewedAtUtc { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public sealed class CreateRefundRequest
    {
        public long PaymentId { get; set; }
        public decimal AmountInr { get; set; }
        public string Reason { get; set; } = string.Empty;
    }
}
