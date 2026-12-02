// Author: Anushka
// Date: 2026-12-02
// Purpose: Repository contract for Module 05 Faculty & Staff stored procedure operations (FR-FAC-01..06).

using CMS.Models.Faculty;

namespace CMS.DataAccess.Faculty
{
    public interface IFacultyRepository
    {
        Task<IReadOnlyList<FacultyProfileDto>> ListProfilesAsync(
            long? departmentId = null,
            string? designation = null,
            string? employmentStatus = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default);

        Task<FacultyProfileDto?> GetProfileByIdAsync(
            long? facultyId = null,
            long? userId = null,
            CancellationToken cancellationToken = default);

        Task<long> UpsertProfileAsync(
            UpsertFacultyProfileRequest request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SubjectAllocationDto>> ListSubjectAllocationsAsync(
            long? facultyId = null,
            long? departmentId = null,
            long? academicYearId = null,
            int? semesterNumber = null,
            long? sectionId = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default);

        Task<long> UpsertSubjectAllocationAsync(
            UpsertSubjectAllocationRequest request,
            long? allocatedByUserId,
            CancellationToken cancellationToken = default);

        Task<int> UpdateSubjectAllocationStatusAsync(
            long subjectAllocationId,
            bool isActive,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<LeaveTypeDto>> ListLeaveTypesAsync(
            bool? activeOnly = null,
            CancellationToken cancellationToken = default);

        Task<long> UpsertLeaveTypeAsync(
            UpsertLeaveTypeRequest request,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<LeaveBalanceDto>> ListLeaveBalancesAsync(
            long? facultyId = null,
            long? academicYearId = null,
            long? departmentId = null,
            CancellationToken cancellationToken = default);

        Task<long> UpsertLeaveBalanceAsync(
            UpsertLeaveBalanceRequest request,
            CancellationToken cancellationToken = default);

        Task<int> InitializeLeaveBalancesForFacultyAsync(
            long facultyId,
            long? academicYearId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FacultyLeaveRequestDto>> ListLeaveRequestsAsync(
            long? facultyId = null,
            long? departmentId = null,
            long? academicYearId = null,
            string? status = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default);

        Task<FacultyLeaveRequestDto?> GetLeaveRequestByIdAsync(
            long leaveRequestId,
            CancellationToken cancellationToken = default);

        Task<long> ApplyLeaveRequestAsync(
            ApplyFacultyLeaveRequest request,
            decimal totalDays,
            CancellationToken cancellationToken = default);

        Task<int> ReviewLeaveRequestAsync(
            long leaveRequestId,
            string newStatus,
            long? reviewedByUserId,
            string? reviewedByRole,
            string? reviewerRemarks,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FacultyWorkloadItemDto>> GetWorkloadReportAsync(
            long? academicYearId = null,
            long? departmentId = null,
            int? semesterNumber = null,
            long? facultyId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FacultyPayrollMonthlyDto>> GetMonthlyPayrollSummaryAsync(
            int year,
            int month,
            long? departmentId = null,
            CancellationToken cancellationToken = default);

        Task<long> SubmitFeedbackAsync(
            SubmitFacultyFeedbackRequest request,
            string submissionHash,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FacultyFeedbackSummaryDto>> GetFeedbackSummaryAsync(
            long? facultyId = null,
            long? departmentId = null,
            long? academicYearId = null,
            long? courseId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FacultyFeedbackCommentDto>> ListFeedbackCommentsAsync(
            long facultyId,
            long? courseId = null,
            long? academicYearId = null,
            CancellationToken cancellationToken = default);
    }
}
