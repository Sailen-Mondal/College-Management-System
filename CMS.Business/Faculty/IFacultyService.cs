// Author: Anushka
// Date: 2026-12-02
// Purpose: Business service contract for Module 05 Faculty & Staff Management (FR-FAC-01..06).

using CMS.Models.Faculty;

namespace CMS.Business.Faculty
{
    public interface IFacultyService
    {
        Task<IReadOnlyList<FacultyDirectoryItemDto>> ListDirectoryAsync(
            long? departmentId = null,
            CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FacultyProfileDto>> ListProfilesAsync(
            long? departmentId = null,
            string? designation = null,
            string? employmentStatus = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default);

        Task<FacultyProfileDto> GetProfileAsync(
            long facultyId,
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

        Task<IReadOnlyList<FacultyLeaveRequestDto>> ListLeaveRequestsAsync(
            long? facultyId = null,
            long? departmentId = null,
            long? academicYearId = null,
            string? status = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default);

        Task<long> ApplyLeaveAsync(
            ApplyFacultyLeaveRequest request,
            CancellationToken cancellationToken = default);

        Task<int> ReviewLeaveAsync(
            long leaveRequestId,
            ReviewFacultyLeaveRequest request,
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

        Task<byte[]> ExportMonthlyPayrollExcelAsync(
            int year,
            int month,
            long? departmentId = null,
            CancellationToken cancellationToken = default);

        Task<long> SubmitFeedbackAsync(
            SubmitFacultyFeedbackRequest request,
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
