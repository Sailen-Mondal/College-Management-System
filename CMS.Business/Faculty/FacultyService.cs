// Author: Anushka
// Date: 2026-12-02
// Purpose: Implements Faculty & Staff business rules, IDOR ownership checks, leave balance enforcement, workload analytics, payroll Excel export, and anonymous feedback (FR-FAC-01..06).

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.Faculty;
using CMS.Models.Common;
using CMS.Models.Faculty;

namespace CMS.Business.Faculty
{
    public sealed class FacultyService : IFacultyService
    {
        private readonly IFacultyRepository _repository;
        private readonly IExcelExporter _excelExporter;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;
        private readonly INotificationDispatcher? _notificationDispatcher;

        public FacultyService(
            IFacultyRepository repository,
            IExcelExporter excelExporter,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null,
            INotificationDispatcher? notificationDispatcher = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentNullException.ThrowIfNull(excelExporter);

            _repository = repository;
            _excelExporter = excelExporter;
            _currentUser = currentUser;
            _auditService = auditService;
            _notificationDispatcher = notificationDispatcher;
        }

        public async Task<IReadOnlyList<FacultyDirectoryItemDto>> ListDirectoryAsync(
            long? departmentId = null,
            CancellationToken cancellationToken = default)
        {
            var profiles = await _repository
                .ListProfilesAsync(departmentId, null, "Active", null, cancellationToken)
                .ConfigureAwait(false);

            return profiles
                .Select(p => new FacultyDirectoryItemDto
                {
                    FacultyId = p.FacultyId,
                    DepartmentId = p.DepartmentId,
                    DepartmentCode = p.DepartmentCode,
                    DepartmentName = p.DepartmentName,
                    EmployeeCode = p.EmployeeCode,
                    FullName = p.FullName,
                    Designation = p.Designation,
                    IsHod = p.IsHod,
                    OfficeRoom = p.OfficeRoom
                })
                .ToArray();
        }

        public async Task<IReadOnlyList<FacultyProfileDto>> ListProfilesAsync(
            long? departmentId = null,
            string? designation = null,
            string? employmentStatus = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            if (IsAuthenticatedCaller())
            {
                if (IsAdminOrPayrollStaff())
                {
                    return await _repository
                        .ListProfilesAsync(departmentId, designation, employmentStatus, searchTerm, cancellationToken)
                        .ConfigureAwait(false);
                }

                if (_currentUser!.IsInRole(SecurityConstants.HOD))
                {
                    var scopedDeptId = ResolveDepartmentScope(departmentId);
                    return await _repository
                        .ListProfilesAsync(scopedDeptId, designation, employmentStatus, searchTerm, cancellationToken)
                        .ConfigureAwait(false);
                }

                if (_currentUser.IsInRole(SecurityConstants.FACULTY))
                {
                    var own = await ResolveOwnFacultyProfileAsync(cancellationToken).ConfigureAwait(false);
                    if (own == null)
                    {
                        return Array.Empty<FacultyProfileDto>();
                    }

                    if (departmentId.HasValue && own.DepartmentId != departmentId.Value)
                    {
                        throw new UnauthorizedAccessException("Faculty members cannot inspect another department's staff roster.");
                    }

                    return new[] { own };
                }

                throw new UnauthorizedAccessException("You are not authorized to view detailed faculty profiles.");
            }

            return await _repository
                .ListProfilesAsync(departmentId, designation, employmentStatus, searchTerm, cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task<FacultyProfileDto> GetProfileAsync(
            long facultyId,
            CancellationToken cancellationToken = default)
        {
            if (facultyId <= 0)
            {
                throw new ArgumentException("Valid FacultyId is required.", nameof(facultyId));
            }

            var profile = await _repository.GetProfileByIdAsync(facultyId: facultyId, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (profile == null)
            {
                throw new KeyNotFoundException($"Faculty profile {facultyId} was not found.");
            }

            EnsureCanAccessFacultyProfile(profile);
            return profile;
        }

        public async Task<long> UpsertProfileAsync(
            UpsertFacultyProfileRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.DepartmentId <= 0)
            {
                throw new ArgumentException("Valid DepartmentId is required.", nameof(request));
            }

            EnsureRequired(request.EmployeeCode, nameof(request.EmployeeCode));
            EnsureRequired(request.FirstName, nameof(request.FirstName));
            EnsureRequired(request.Email, nameof(request.Email));
            EnsureRequired(request.Designation, nameof(request.Designation));
            EnsureRequired(request.Qualification, nameof(request.Qualification));

            if (!IsAllowedValue(request.EmploymentType, FacultyEntityConstants.EmploymentTypes))
            {
                throw new ArgumentException($"Invalid EmploymentType '{request.EmploymentType}'.", nameof(request));
            }

            if (!IsAllowedValue(request.EmploymentStatus, FacultyEntityConstants.EmploymentStatuses))
            {
                throw new ArgumentException($"Invalid EmploymentStatus '{request.EmploymentStatus}'.", nameof(request));
            }

            if (request.ExperienceYears < 0 || request.ExperienceYears > 70)
            {
                throw new ArgumentException("ExperienceYears must be between 0 and 70.", nameof(request));
            }

            if (request.MaxWeeklyHours < 0 || request.MaxWeeklyHours > 60)
            {
                throw new ArgumentException("MaxWeeklyHours must be between 0 and 60.", nameof(request));
            }

            if (request.DateOfBirth.HasValue && request.DateOfBirth.Value.Date >= request.DateOfJoining.Date)
            {
                throw new ArgumentException("DateOfBirth must be earlier than DateOfJoining.", nameof(request));
            }

            request.EmployeeCode = request.EmployeeCode.Trim().ToUpperInvariant();
            request.FirstName = request.FirstName.Trim();
            request.LastName = string.IsNullOrWhiteSpace(request.LastName) ? null : request.LastName.Trim();
            request.Email = request.Email.Trim().ToLowerInvariant();
            request.Phone = string.IsNullOrWhiteSpace(request.Phone) ? null : request.Phone.Trim();
            request.Designation = request.Designation.Trim();
            request.Qualification = request.Qualification.Trim();
            request.Specialization = string.IsNullOrWhiteSpace(request.Specialization) ? null : request.Specialization.Trim();
            request.OfficeRoom = string.IsNullOrWhiteSpace(request.OfficeRoom) ? null : request.OfficeRoom.Trim();

            var isCreate = !request.FacultyId.HasValue || request.FacultyId.Value <= 0;
            var facultyId = await _repository.UpsertProfileAsync(request, cancellationToken).ConfigureAwait(false);

            if (isCreate)
            {
                await _repository.InitializeLeaveBalancesForFacultyAsync(facultyId, null, cancellationToken).ConfigureAwait(false);
            }

            await TryAuditAsync("UPSERT", "fac.FacultyProfiles", facultyId, request, cancellationToken).ConfigureAwait(false);
            return facultyId;
        }

        public async Task<IReadOnlyList<SubjectAllocationDto>> ListSubjectAllocationsAsync(
            long? facultyId = null,
            long? departmentId = null,
            long? academicYearId = null,
            int? semesterNumber = null,
            long? sectionId = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            var effectiveFacultyId = facultyId;
            var effectiveDeptId = departmentId;

            if (IsAuthenticatedCaller() && !IsAdminStaff() && !_currentUser!.IsInRole(SecurityConstants.STUDENT))
            {
                if (_currentUser.IsInRole(SecurityConstants.HOD))
                {
                    effectiveDeptId = ResolveDepartmentScope(departmentId);
                }
                else if (_currentUser.IsInRole(SecurityConstants.FACULTY))
                {
                    effectiveFacultyId = await EnforceFacultySelfScopeAsync(facultyId, cancellationToken).ConfigureAwait(false);
                }
            }

            return await _repository
                .ListSubjectAllocationsAsync(effectiveFacultyId, effectiveDeptId, academicYearId, semesterNumber, sectionId, activeOnly, cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task<long> UpsertSubjectAllocationAsync(
            UpsertSubjectAllocationRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.FacultyId <= 0 || request.CourseId <= 0 || request.SectionId <= 0 || request.AcademicYearId <= 0)
            {
                throw new ArgumentException("Valid FacultyId, CourseId, SectionId, and AcademicYearId are required.", nameof(request));
            }

            if (request.SemesterNumber < 1 || request.SemesterNumber > 12)
            {
                throw new ArgumentException("SemesterNumber must be between 1 and 12.", nameof(request));
            }

            if (request.WeeklyHours <= 0 || request.WeeklyHours > 40)
            {
                throw new ArgumentException("WeeklyHours must be greater than 0 and at most 40.", nameof(request));
            }

            if (!IsAllowedValue(request.RoleType, FacultyEntityConstants.AllocationRoles))
            {
                throw new ArgumentException($"Invalid RoleType '{request.RoleType}'.", nameof(request));
            }

            var profile = await _repository
                .GetProfileByIdAsync(facultyId: request.FacultyId, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (profile == null)
            {
                throw new KeyNotFoundException($"Faculty profile {request.FacultyId} was not found.");
            }

            if (!string.Equals(profile.EmploymentStatus, "Active", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Subject allocation is permitted only for Active faculty members.");
            }

            EnsureHodDepartmentAccess(profile.DepartmentId, "HOD can allocate subjects only within their own department.");

            if (request.IsActive && !request.AllowOverload && profile.MaxWeeklyHours > 0)
            {
                var existing = await _repository
                    .ListSubjectAllocationsAsync(
                        facultyId: request.FacultyId,
                        academicYearId: request.AcademicYearId,
                        semesterNumber: request.SemesterNumber,
                        activeOnly: true,
                        cancellationToken: cancellationToken)
                    .ConfigureAwait(false);

                var currentHours = existing
                    .Where(a => !request.SubjectAllocationId.HasValue || a.SubjectAllocationId != request.SubjectAllocationId.Value)
                    .Sum(a => a.WeeklyHours);

                if (currentHours + request.WeeklyHours > profile.MaxWeeklyHours)
                {
                    throw new InvalidOperationException(
                        $"Weekly workload {currentHours + request.WeeklyHours:0.#} hrs exceeds MaxWeeklyHours ({profile.MaxWeeklyHours} hrs) for {profile.FullName}.");
                }
            }

            request.Remarks = string.IsNullOrWhiteSpace(request.Remarks) ? null : request.Remarks.Trim();

            var id = await _repository
                .UpsertSubjectAllocationAsync(request, _currentUser?.UserId, cancellationToken)
                .ConfigureAwait(false);

            await TryAuditAsync("ALLOCATE", "fac.SubjectAllocations", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<int> UpdateSubjectAllocationStatusAsync(
            long subjectAllocationId,
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            if (subjectAllocationId <= 0)
            {
                throw new ArgumentException("Valid SubjectAllocationId is required.", nameof(subjectAllocationId));
            }

            if (IsAuthenticatedCaller() && !IsAdminStaff() && _currentUser!.IsInRole(SecurityConstants.HOD) && _currentUser.DepartmentId.HasValue)
            {
                var all = await _repository.ListSubjectAllocationsAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
                var target = all.FirstOrDefault(a => a.SubjectAllocationId == subjectAllocationId)
                    ?? throw new KeyNotFoundException($"Subject allocation {subjectAllocationId} was not found.");

                EnsureHodDepartmentAccess(target.DepartmentId, "HOD can modify subject allocations only within their own department.");
            }

            var updated = await _repository
                .UpdateSubjectAllocationStatusAsync(subjectAllocationId, isActive, cancellationToken)
                .ConfigureAwait(false);

            await TryAuditAsync("STATUS_CHANGE", "fac.SubjectAllocations", subjectAllocationId, new { IsActive = isActive }, cancellationToken).ConfigureAwait(false);
            return updated;
        }

        public Task<IReadOnlyList<LeaveTypeDto>> ListLeaveTypesAsync(
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListLeaveTypesAsync(activeOnly, cancellationToken);
        }

        public async Task<long> UpsertLeaveTypeAsync(
            UpsertLeaveTypeRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureRequired(request.LeaveCode, nameof(request.LeaveCode));
            EnsureRequired(request.LeaveName, nameof(request.LeaveName));

            if (request.DefaultAnnualQuota < 0 || request.DefaultAnnualQuota > 366)
            {
                throw new ArgumentException("DefaultAnnualQuota must be between 0 and 366.", nameof(request));
            }

            if (request.MaxConsecutiveDays < 1 || request.MaxConsecutiveDays > 366)
            {
                throw new ArgumentException("MaxConsecutiveDays must be between 1 and 366.", nameof(request));
            }

            request.LeaveCode = request.LeaveCode.Trim().ToUpperInvariant();
            request.LeaveName = request.LeaveName.Trim();

            var id = await _repository.UpsertLeaveTypeAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "fac.LeaveTypes", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<IReadOnlyList<LeaveBalanceDto>> ListLeaveBalancesAsync(
            long? facultyId = null,
            long? academicYearId = null,
            long? departmentId = null,
            CancellationToken cancellationToken = default)
        {
            var effectiveFacultyId = facultyId;
            var effectiveDeptId = departmentId;

            if (IsAuthenticatedCaller() && !IsAdminStaff())
            {
                if (_currentUser!.IsInRole(SecurityConstants.HOD))
                {
                    if (effectiveFacultyId.HasValue)
                    {
                        var targetProfile = await _repository
                            .GetProfileByIdAsync(facultyId: effectiveFacultyId.Value, cancellationToken: cancellationToken)
                            .ConfigureAwait(false);
                        if (targetProfile != null)
                        {
                            EnsureHodDepartmentAccess(targetProfile.DepartmentId, "HOD can view leave balances only within their department.");
                        }
                    }
                    else
                    {
                        effectiveDeptId = ResolveDepartmentScope(departmentId);
                    }
                }
                else if (_currentUser.IsInRole(SecurityConstants.FACULTY))
                {
                    effectiveFacultyId = await EnforceFacultySelfScopeAsync(facultyId, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    throw new UnauthorizedAccessException("You are not authorized to view faculty leave balances.");
                }
            }

            return await _repository
                .ListLeaveBalancesAsync(effectiveFacultyId, academicYearId, effectiveDeptId, cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task<long> UpsertLeaveBalanceAsync(
            UpsertLeaveBalanceRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.FacultyId <= 0 || request.AcademicYearId <= 0 || request.LeaveTypeId <= 0)
            {
                throw new ArgumentException("Valid FacultyId, AcademicYearId, and LeaveTypeId are required.", nameof(request));
            }

            if (request.AllocatedDays < 0 || request.CarriedForwardDays < 0)
            {
                throw new ArgumentException("AllocatedDays and CarriedForwardDays cannot be negative.", nameof(request));
            }

            var id = await _repository.UpsertLeaveBalanceAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "fac.LeaveBalances", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<IReadOnlyList<FacultyLeaveRequestDto>> ListLeaveRequestsAsync(
            long? facultyId = null,
            long? departmentId = null,
            long? academicYearId = null,
            string? status = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default)
        {
            var effectiveFacultyId = facultyId;
            var effectiveDeptId = departmentId;

            if (IsAuthenticatedCaller() && !IsAdminStaff())
            {
                if (_currentUser!.IsInRole(SecurityConstants.HOD))
                {
                    if (effectiveFacultyId.HasValue)
                    {
                        var targetProfile = await _repository
                            .GetProfileByIdAsync(facultyId: effectiveFacultyId.Value, cancellationToken: cancellationToken)
                            .ConfigureAwait(false);
                        if (targetProfile != null)
                        {
                            EnsureHodDepartmentAccess(targetProfile.DepartmentId, "HOD can view leave requests only within their department.");
                        }
                    }
                    else
                    {
                        effectiveDeptId = ResolveDepartmentScope(departmentId);
                    }
                }
                else if (_currentUser.IsInRole(SecurityConstants.FACULTY))
                {
                    effectiveFacultyId = await EnforceFacultySelfScopeAsync(facultyId, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    throw new UnauthorizedAccessException("You are not authorized to view faculty leave requests.");
                }
            }

            return await _repository
                .ListLeaveRequestsAsync(effectiveFacultyId, effectiveDeptId, academicYearId, status, fromDate, toDate, cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task<long> ApplyLeaveAsync(
            ApplyFacultyLeaveRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            if (IsAuthenticatedCaller() && !IsAdminStaff())
            {
                if (!_currentUser!.HasAnyRole(SecurityConstants.FACULTY, SecurityConstants.HOD))
                {
                    throw new UnauthorizedAccessException("Only faculty members or administrators can submit leave requests.");
                }

                var ownFacultyId = await ResolveCallerFacultyIdAsync(cancellationToken).ConfigureAwait(false);
                if (request.FacultyId <= 0 && ownFacultyId.HasValue)
                {
                    request.FacultyId = ownFacultyId.Value;
                }
                else if (ownFacultyId.HasValue && request.FacultyId != ownFacultyId.Value)
                {
                    throw new UnauthorizedAccessException("You may apply leave only for your own faculty profile.");
                }
            }

            if (request.FacultyId <= 0 || request.AcademicYearId <= 0 || request.LeaveTypeId <= 0)
            {
                throw new ArgumentException("Valid FacultyId, AcademicYearId, and LeaveTypeId are required.", nameof(request));
            }

            EnsureRequired(request.Reason, nameof(request.Reason));

            var fromDate = request.FromDate.Date;
            var toDate = request.ToDate.Date;
            if (toDate < fromDate)
            {
                throw new ArgumentException("ToDate must be on or after FromDate.", nameof(request));
            }

            if (request.IsHalfDay && fromDate != toDate)
            {
                throw new ArgumentException("Half-day leave requests must have identical FromDate and ToDate.", nameof(request));
            }

            if (request.SubstituteFacultyId.HasValue && request.SubstituteFacultyId.Value == request.FacultyId)
            {
                throw new ArgumentException("SubstituteFacultyId cannot be the same as FacultyId.", nameof(request));
            }

            var totalDays = request.IsHalfDay
                ? 0.5m
                : (decimal)(toDate - fromDate).Days + 1m;

            var balances = await _repository
                .ListLeaveBalancesAsync(request.FacultyId, request.AcademicYearId, null, cancellationToken)
                .ConfigureAwait(false);

            var matchingBalance = balances.FirstOrDefault(b => b.LeaveTypeId == request.LeaveTypeId);
            if (matchingBalance == null)
            {
                throw new InvalidOperationException("Leave balance is not provisioned for this faculty, academic year, and leave type.");
            }

            if (matchingBalance.RemainingDays < totalDays)
            {
                throw new InvalidOperationException(
                    $"Insufficient {matchingBalance.LeaveCode} leave balance. Available: {matchingBalance.RemainingDays:0.#} day(s), requested: {totalDays:0.#} day(s).");
            }

            request.Reason = request.Reason.Trim();
            var leaveRequestId = await _repository.ApplyLeaveRequestAsync(request, totalDays, cancellationToken).ConfigureAwait(false);

            await TryAuditAsync("APPLY_LEAVE", "fac.FacultyLeaveRequests", leaveRequestId, request, cancellationToken).ConfigureAwait(false);
            return leaveRequestId;
        }

        public async Task<int> ReviewLeaveAsync(
            long leaveRequestId,
            ReviewFacultyLeaveRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (leaveRequestId <= 0)
            {
                throw new ArgumentException("Valid LeaveRequestId is required.", nameof(leaveRequestId));
            }

            var normalizedStatus = NormalizeReviewStatus(request.NewStatus);
            var existing = await _repository.GetLeaveRequestByIdAsync(leaveRequestId, cancellationToken).ConfigureAwait(false);
            if (existing == null)
            {
                throw new KeyNotFoundException($"Leave request {leaveRequestId} was not found.");
            }

            if (IsAuthenticatedCaller())
            {
                var isAdmin = IsAdminStaff();
                var callerFacultyId = await ResolveCallerFacultyIdAsync(cancellationToken).ConfigureAwait(false);

                if (string.Equals(normalizedStatus, "Cancelled", StringComparison.Ordinal))
                {
                    var isOwner = callerFacultyId.HasValue && callerFacultyId.Value == existing.FacultyId;
                    if (!isAdmin)
                    {
                        if (!isOwner && !(_currentUser!.IsInRole(SecurityConstants.HOD) && (!_currentUser.DepartmentId.HasValue || _currentUser.DepartmentId.Value == existing.DepartmentId)))
                        {
                            throw new UnauthorizedAccessException("You are not authorized to cancel this leave request.");
                        }

                        if (isOwner && string.Equals(existing.Status, "Approved", StringComparison.OrdinalIgnoreCase))
                        {
                            throw new UnauthorizedAccessException("Approved leaves require HOD or Principal approval to cancel.");
                        }
                    }
                }
                else
                {
                    if (!_currentUser!.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.HOD))
                    {
                        throw new UnauthorizedAccessException("Only HOD, Principal, or Admin staff can review leave requests.");
                    }

                    if (!isAdmin && callerFacultyId.HasValue && callerFacultyId.Value == existing.FacultyId)
                    {
                        throw new UnauthorizedAccessException("You cannot approve or reject your own leave request.");
                    }

                    if (!isAdmin && _currentUser.IsInRole(SecurityConstants.HOD))
                    {
                        EnsureHodDepartmentAccess(existing.DepartmentId, "HOD can review leave requests only within their own department.");
                    }
                }
            }

            var reviewedByRole = _currentUser?.RoleCodes.FirstOrDefault() ?? "SYSTEM";
            var remarks = string.IsNullOrWhiteSpace(request.ReviewerRemarks) ? null : request.ReviewerRemarks.Trim();

            var updated = await _repository
                .ReviewLeaveRequestAsync(leaveRequestId, normalizedStatus, _currentUser?.UserId, reviewedByRole, remarks, cancellationToken)
                .ConfigureAwait(false);

            await TryAuditAsync($"LEAVE_{normalizedStatus.ToUpperInvariant()}", "fac.FacultyLeaveRequests", leaveRequestId, request, cancellationToken).ConfigureAwait(false);

            if (!string.IsNullOrWhiteSpace(existing.FacultyEmail)
                && normalizedStatus is "Approved" or "Rejected")
            {
                await TryNotifyAsync(
                    "FACULTY_LEAVE_DECISION",
                    existing.FacultyEmail,
                    $"Leave Request #{leaveRequestId} {normalizedStatus}",
                    new
                    {
                        LeaveRequestId = leaveRequestId,
                        existing.FacultyName,
                        existing.LeaveCode,
                        FromDate = existing.FromDate.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture),
                        ToDate = existing.ToDate.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture),
                        Status = normalizedStatus,
                        Remarks = remarks
                    },
                    cancellationToken).ConfigureAwait(false);
            }

            return updated;
        }

        public async Task<IReadOnlyList<FacultyWorkloadItemDto>> GetWorkloadReportAsync(
            long? academicYearId = null,
            long? departmentId = null,
            int? semesterNumber = null,
            long? facultyId = null,
            CancellationToken cancellationToken = default)
        {
            var effectiveFacultyId = facultyId;
            var effectiveDeptId = departmentId;

            if (IsAuthenticatedCaller() && !IsAdminStaff())
            {
                if (_currentUser!.IsInRole(SecurityConstants.HOD))
                {
                    effectiveDeptId = ResolveDepartmentScope(departmentId);
                }
                else if (_currentUser.IsInRole(SecurityConstants.FACULTY))
                {
                    effectiveFacultyId = await EnforceFacultySelfScopeAsync(facultyId, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    throw new UnauthorizedAccessException("You are not authorized to view faculty workload reports.");
                }
            }

            return await _repository
                .GetWorkloadReportAsync(academicYearId, effectiveDeptId, semesterNumber, effectiveFacultyId, cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<FacultyPayrollMonthlyDto>> GetMonthlyPayrollSummaryAsync(
            int year,
            int month,
            long? departmentId = null,
            CancellationToken cancellationToken = default)
        {
            if (year < 2000 || year > 2100)
            {
                throw new ArgumentException("Year must be between 2000 and 2100.", nameof(year));
            }

            if (month < 1 || month > 12)
            {
                throw new ArgumentException("Month must be between 1 and 12.", nameof(month));
            }

            var effectiveDeptId = departmentId;
            if (IsAuthenticatedCaller() && !IsAdminOrPayrollStaff())
            {
                if (_currentUser!.IsInRole(SecurityConstants.HOD))
                {
                    effectiveDeptId = ResolveDepartmentScope(departmentId);
                }
                else
                {
                    throw new UnauthorizedAccessException("You are not authorized to access monthly faculty payroll summaries.");
                }
            }

            return await _repository
                .GetMonthlyPayrollSummaryAsync(year, month, effectiveDeptId, cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task<byte[]> ExportMonthlyPayrollExcelAsync(
            int year,
            int month,
            long? departmentId = null,
            CancellationToken cancellationToken = default)
        {
            var rows = await GetMonthlyPayrollSummaryAsync(year, month, departmentId, cancellationToken).ConfigureAwait(false);
            var monthLabel = new DateTime(year, month, 1).ToString("MMM yyyy", CultureInfo.InvariantCulture);

            var dataRows = rows.Select(r => (IReadOnlyList<object?>)new object?[]
            {
                r.EmployeeCode,
                r.FacultyName,
                r.DepartmentCode,
                r.Designation,
                r.EmploymentType,
                monthLabel,
                r.TotalCalendarDays,
                r.HolidayDays,
                r.WorkingDays,
                r.PaidLeaveDays,
                r.UnpaidLeaveDays,
                r.PendingLeaveDays,
                r.PayableDays
            }).ToArray();

            var bytes = _excelExporter.Export(new ExcelExportRequest
            {
                SheetName = $"Payroll_{year}_{month:00}",
                Title = $"Faculty Monthly Payroll Attendance & Leave Summary - {monthLabel}",
                Headers = new[]
                {
                    "Employee Code",
                    "Faculty Name",
                    "Department",
                    "Designation",
                    "Employment Type",
                    "Month",
                    "Calendar Days",
                    "Holidays",
                    "Working Days",
                    "Paid Leave Days",
                    "Unpaid Leave Days (LWP)",
                    "Pending Leave Days",
                    "Payable Days"
                },
                Rows = dataRows
            });

            await TryAuditAsync(
                "EXPORT_PAYROLL",
                "fac.FacultyLeaveRequests",
                $"{year:0000}-{month:00}",
                new { Year = year, Month = month, DepartmentId = departmentId, RowCount = rows.Count },
                cancellationToken).ConfigureAwait(false);

            return bytes;
        }

        public async Task<long> SubmitFeedbackAsync(
            SubmitFacultyFeedbackRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.FacultyId <= 0 || request.CourseId <= 0 || request.AcademicYearId <= 0)
            {
                throw new ArgumentException("Valid FacultyId, CourseId, and AcademicYearId are required.", nameof(request));
            }

            if (request.SemesterNumber < 1 || request.SemesterNumber > 12)
            {
                throw new ArgumentException("SemesterNumber must be between 1 and 12.", nameof(request));
            }

            ValidateRating(request.TeachingClarityRating, nameof(request.TeachingClarityRating));
            ValidateRating(request.PunctualityRating, nameof(request.PunctualityRating));
            ValidateRating(request.SubjectKnowledgeRating, nameof(request.SubjectKnowledgeRating));
            ValidateRating(request.InteractionRating, nameof(request.InteractionRating));

            string actorKey;
            if (IsAuthenticatedCaller())
            {
                if (!_currentUser!.IsInRole(SecurityConstants.STUDENT))
                {
                    throw new UnauthorizedAccessException("Only students can submit anonymous faculty feedback.");
                }

                actorKey = _currentUser.StudentId?.ToString(CultureInfo.InvariantCulture)
                    ?? _currentUser.UserId?.ToString(CultureInfo.InvariantCulture)
                    ?? throw new UnauthorizedAccessException("Authenticated student identity is required to submit feedback.");
            }
            else
            {
                actorKey = "test-student";
            }

            request.Comments = string.IsNullOrWhiteSpace(request.Comments) ? null : request.Comments.Trim();
            var submissionHash = ComputeAnonymousSubmissionHash(
                actorKey,
                request.FacultyId,
                request.CourseId,
                request.AcademicYearId,
                request.SemesterNumber);

            return await _repository.SubmitFeedbackAsync(request, submissionHash, cancellationToken).ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<FacultyFeedbackSummaryDto>> GetFeedbackSummaryAsync(
            long? facultyId = null,
            long? departmentId = null,
            long? academicYearId = null,
            long? courseId = null,
            CancellationToken cancellationToken = default)
        {
            var effectiveFacultyId = facultyId;
            var effectiveDeptId = departmentId;

            if (IsAuthenticatedCaller() && !IsAdminStaff())
            {
                if (_currentUser!.IsInRole(SecurityConstants.HOD))
                {
                    effectiveDeptId = ResolveDepartmentScope(departmentId);
                }
                else if (_currentUser.IsInRole(SecurityConstants.FACULTY))
                {
                    effectiveFacultyId = await EnforceFacultySelfScopeAsync(facultyId, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    throw new UnauthorizedAccessException("You are not authorized to view faculty feedback summaries.");
                }
            }

            return await _repository
                .GetFeedbackSummaryAsync(effectiveFacultyId, effectiveDeptId, academicYearId, courseId, cancellationToken)
                .ConfigureAwait(false);
        }

        public async Task<IReadOnlyList<FacultyFeedbackCommentDto>> ListFeedbackCommentsAsync(
            long facultyId,
            long? courseId = null,
            long? academicYearId = null,
            CancellationToken cancellationToken = default)
        {
            if (facultyId <= 0)
            {
                throw new ArgumentException("Valid FacultyId is required.", nameof(facultyId));
            }

            if (IsAuthenticatedCaller() && !IsAdminStaff())
            {
                if (_currentUser!.IsInRole(SecurityConstants.HOD))
                {
                    var profile = await _repository.GetProfileByIdAsync(facultyId: facultyId, cancellationToken: cancellationToken).ConfigureAwait(false);
                    if (profile != null)
                    {
                        EnsureHodDepartmentAccess(profile.DepartmentId, "HOD can view feedback comments only within their department.");
                    }
                }
                else if (_currentUser.IsInRole(SecurityConstants.FACULTY))
                {
                    await EnforceFacultySelfScopeAsync(facultyId, cancellationToken).ConfigureAwait(false);
                }
                else
                {
                    throw new UnauthorizedAccessException("You are not authorized to view faculty feedback comments.");
                }
            }

            return await _repository
                .ListFeedbackCommentsAsync(facultyId, courseId, academicYearId, cancellationToken)
                .ConfigureAwait(false);
        }

        private bool IsAuthenticatedCaller() => _currentUser?.IsAuthenticated == true;

        private bool IsAdminStaff() => _currentUser != null && _currentUser.HasAnyRole(
            SecurityConstants.SUPER_ADMIN,
            SecurityConstants.PRINCIPAL,
            SecurityConstants.REGISTRAR);

        private bool IsAdminOrPayrollStaff() => _currentUser != null && _currentUser.HasAnyRole(
            SecurityConstants.SUPER_ADMIN,
            SecurityConstants.PRINCIPAL,
            SecurityConstants.REGISTRAR,
            SecurityConstants.ACCOUNTANT);

        private long? ResolveDepartmentScope(long? requestedDepartmentId)
        {
            if (_currentUser?.DepartmentId is long userDeptId)
            {
                if (requestedDepartmentId.HasValue && requestedDepartmentId.Value != userDeptId)
                {
                    throw new UnauthorizedAccessException("Access is restricted to your assigned department.");
                }

                return userDeptId;
            }

            return requestedDepartmentId;
        }

        private void EnsureHodDepartmentAccess(long targetDepartmentId, string message)
        {
            if (IsAuthenticatedCaller()
                && !IsAdminStaff()
                && _currentUser!.IsInRole(SecurityConstants.HOD)
                && _currentUser.DepartmentId.HasValue
                && _currentUser.DepartmentId.Value != targetDepartmentId)
            {
                throw new UnauthorizedAccessException(message);
            }
        }

        private async Task<long?> ResolveCallerFacultyIdAsync(CancellationToken cancellationToken)
        {
            if (_currentUser?.FacultyId is long claimFacultyId)
            {
                return claimFacultyId;
            }

            if (_currentUser?.UserId is long userId)
            {
                var profile = await _repository.GetProfileByIdAsync(userId: userId, cancellationToken: cancellationToken).ConfigureAwait(false);
                return profile?.FacultyId;
            }

            return null;
        }

        private async Task<FacultyProfileDto?> ResolveOwnFacultyProfileAsync(CancellationToken cancellationToken)
        {
            if (_currentUser?.FacultyId is long claimFacultyId)
            {
                return await _repository.GetProfileByIdAsync(facultyId: claimFacultyId, cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            if (_currentUser?.UserId is long userId)
            {
                return await _repository.GetProfileByIdAsync(userId: userId, cancellationToken: cancellationToken).ConfigureAwait(false);
            }

            return null;
        }

        private async Task<long> EnforceFacultySelfScopeAsync(long? requestedFacultyId, CancellationToken cancellationToken)
        {
            var ownFacultyId = await ResolveCallerFacultyIdAsync(cancellationToken).ConfigureAwait(false);
            if (!ownFacultyId.HasValue)
            {
                throw new UnauthorizedAccessException("Faculty profile identity could not be resolved for the current user.");
            }

            if (requestedFacultyId.HasValue && requestedFacultyId.Value != ownFacultyId.Value)
            {
                throw new UnauthorizedAccessException("Faculty members can access only their own records.");
            }

            return ownFacultyId.Value;
        }

        private void EnsureCanAccessFacultyProfile(FacultyProfileDto profile)
        {
            if (!IsAuthenticatedCaller() || IsAdminOrPayrollStaff())
            {
                return;
            }

            if (_currentUser!.IsInRole(SecurityConstants.HOD))
            {
                EnsureHodDepartmentAccess(profile.DepartmentId, "HOD can inspect faculty profiles only within their department.");
                return;
            }

            if (_currentUser.IsInRole(SecurityConstants.FACULTY))
            {
                var matchesFacultyId = _currentUser.FacultyId.HasValue && _currentUser.FacultyId.Value == profile.FacultyId;
                var matchesUserId = _currentUser.UserId.HasValue && profile.UserId.HasValue && _currentUser.UserId.Value == profile.UserId.Value;
                if (!matchesFacultyId && !matchesUserId)
                {
                    throw new UnauthorizedAccessException("Faculty members can view only their own profile.");
                }

                return;
            }

            throw new UnauthorizedAccessException("You are not authorized to inspect this faculty profile.");
        }

        private static string ComputeAnonymousSubmissionHash(
            string actorKey,
            long facultyId,
            long courseId,
            long academicYearId,
            int semesterNumber)
        {
            var raw = string.Create(
                CultureInfo.InvariantCulture,
                $"CMS-FAC-FB-V1|{actorKey}|{facultyId}|{courseId}|{academicYearId}|{semesterNumber}");

            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(raw));
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }

        private static string NormalizeReviewStatus(string status)
        {
            if (string.Equals(status, "HodApproved", StringComparison.OrdinalIgnoreCase))
            {
                return "HodApproved";
            }

            if (string.Equals(status, "Approved", StringComparison.OrdinalIgnoreCase))
            {
                return "Approved";
            }

            if (string.Equals(status, "Rejected", StringComparison.OrdinalIgnoreCase))
            {
                return "Rejected";
            }

            if (string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return "Cancelled";
            }

            throw new ArgumentException($"Unsupported leave review status '{status}'.", nameof(status));
        }

        private static void ValidateRating(int rating, string fieldName)
        {
            if (rating < 1 || rating > 5)
            {
                throw new ArgumentException($"{fieldName} must be between 1 and 5.", fieldName);
            }
        }

        private static void EnsureRequired(string? value, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"{fieldName} is required.", fieldName);
            }
        }

        private static bool IsAllowedValue(string? value, IReadOnlyList<string> allowed)
        {
            return !string.IsNullOrWhiteSpace(value)
                && allowed.Any(item => string.Equals(item, value.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        private Task TryAuditAsync(
            string action,
            string entityName,
            long entityId,
            object payload,
            CancellationToken cancellationToken)
        {
            return TryAuditAsync(action, entityName, entityId.ToString(CultureInfo.InvariantCulture), payload, cancellationToken);
        }

        private async Task TryAuditAsync(
            string action,
            string entityName,
            string entityId,
            object payload,
            CancellationToken cancellationToken)
        {
            if (_auditService == null)
            {
                return;
            }

            await _auditService.WriteAsync(new AuditLogWriteRequest
            {
                UserId = _currentUser?.UserId,
                Action = action,
                EntityName = entityName,
                EntityId = entityId,
                NewValuesJson = JsonSerializer.Serialize(payload),
                IpAddress = _currentUser?.IpAddress,
                CorrelationId = _currentUser?.CorrelationId
            }, cancellationToken).ConfigureAwait(false);
        }

        private async Task TryNotifyAsync(
            string jobType,
            string recipient,
            string subject,
            object payload,
            CancellationToken cancellationToken)
        {
            if (_notificationDispatcher == null)
            {
                return;
            }

            await _notificationDispatcher.EnqueueAsync(new NotificationDispatchRequest
            {
                JobType = jobType,
                Channel = "EMAIL",
                Recipient = recipient,
                Subject = subject,
                PayloadJson = JsonSerializer.Serialize(payload),
                CorrelationId = _currentUser?.CorrelationId
            }, cancellationToken).ConfigureAwait(false);
        }
    }
}
