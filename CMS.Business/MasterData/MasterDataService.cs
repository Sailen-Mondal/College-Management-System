// Author: Anushka
// Date: 2026-12-02
// Purpose: Implements Master Data domain rules, CR #2 academic year transitions, and grading overlap validation.

using System.Globalization;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.MasterData;
using CMS.Models.MasterData;

namespace CMS.Business.MasterData
{
    public sealed class MasterDataService : IMasterDataService
    {
        private static readonly IReadOnlyDictionary<string, string[]> AllowedTransitions =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                [AcademicYearLifecycleStates.Draft] = new[]
                {
                    AcademicYearLifecycleStates.Draft,
                    AcademicYearLifecycleStates.AdmissionsOpen,
                    AcademicYearLifecycleStates.AcademicActive
                },
                [AcademicYearLifecycleStates.AdmissionsOpen] = new[]
                {
                    AcademicYearLifecycleStates.AdmissionsOpen,
                    AcademicYearLifecycleStates.Draft,
                    AcademicYearLifecycleStates.AcademicActive
                },
                [AcademicYearLifecycleStates.AcademicActive] = new[]
                {
                    AcademicYearLifecycleStates.AcademicActive,
                    AcademicYearLifecycleStates.Closing
                },
                [AcademicYearLifecycleStates.Closing] = new[]
                {
                    AcademicYearLifecycleStates.Closing,
                    AcademicYearLifecycleStates.Archived
                },
                [AcademicYearLifecycleStates.Archived] = new[]
                {
                    AcademicYearLifecycleStates.Archived
                }
            };

        private readonly IMasterDataRepository _repository;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;

        public MasterDataService(
            IMasterDataRepository repository,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            _repository = repository;
            _currentUser = currentUser;
            _auditService = auditService;
        }

        public Task<InstitutionProfileDto?> GetInstitutionProfileAsync(CancellationToken cancellationToken = default)
        {
            return _repository.GetInstitutionProfileAsync(cancellationToken);
        }

        public async Task<long> UpsertInstitutionProfileAsync(
            UpsertInstitutionProfileRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureRequired(request.InstitutionCode, nameof(request.InstitutionCode));
            EnsureRequired(request.InstitutionName, nameof(request.InstitutionName));

            request.InstitutionCode = request.InstitutionCode.Trim().ToUpperInvariant();
            request.InstitutionName = request.InstitutionName.Trim();
            request.DefaultCurrency = string.IsNullOrWhiteSpace(request.DefaultCurrency) ? "INR" : request.DefaultCurrency.Trim().ToUpperInvariant();
            request.DateDisplayFormat = string.IsNullOrWhiteSpace(request.DateDisplayFormat) ? "dd-MMM-yyyy" : request.DateDisplayFormat.Trim();

            var id = await _repository
                .UpsertInstitutionProfileAsync(request, _currentUser?.UserId, cancellationToken)
                .ConfigureAwait(false);

            await TryAuditAsync("UPSERT", "mst.InstitutionProfile", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<AcademicYearDto>> ListAcademicYearsAsync(
            string? lifecycleState = null,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListAcademicYearsAsync(lifecycleState, cancellationToken);
        }

        public async Task<long> UpsertAcademicYearAsync(
            UpsertAcademicYearRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureRequired(request.YearCode, nameof(request.YearCode));
            EnsureRequired(request.YearName, nameof(request.YearName));

            if (request.EndDate.Date <= request.StartDate.Date)
            {
                throw new ArgumentException("Academic year end date must be after start date.", nameof(request));
            }

            if (!IsAllowedValue(request.LifecycleState, AcademicYearLifecycleStates.All))
            {
                throw new ArgumentException($"Invalid lifecycle state '{request.LifecycleState}'.", nameof(request));
            }

            request.YearCode = request.YearCode.Trim();
            request.YearName = request.YearName.Trim();

            var id = await _repository.UpsertAcademicYearAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "mst.AcademicYears", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<int> TransitionAcademicYearStateAsync(
            long academicYearId,
            UpdateAcademicYearStateRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (academicYearId <= 0)
            {
                throw new ArgumentException("Valid AcademicYearId is required.", nameof(academicYearId));
            }

            if (!IsAllowedValue(request.LifecycleState, AcademicYearLifecycleStates.All))
            {
                throw new ArgumentException($"Invalid lifecycle state '{request.LifecycleState}'.", nameof(request));
            }

            var years = await _repository.ListAcademicYearsAsync(null, cancellationToken).ConfigureAwait(false);
            var existing = years.FirstOrDefault(y => y.AcademicYearId == academicYearId);
            if (existing == null)
            {
                throw new KeyNotFoundException($"Academic year {academicYearId} was not found.");
            }

            if (!AllowedTransitions.TryGetValue(existing.LifecycleState, out var allowedNext)
                || !allowedNext.Any(s => string.Equals(s, request.LifecycleState, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException(
                    $"Transition from '{existing.LifecycleState}' to '{request.LifecycleState}' is not permitted.");
            }

            // Archived academic years cannot remain the active default year.
            if (string.Equals(request.LifecycleState, AcademicYearLifecycleStates.Archived, StringComparison.OrdinalIgnoreCase)
                && request.IsCurrentDefault == true)
            {
                throw new InvalidOperationException("An Archived academic year cannot be set as the current default.");
            }

            var updated = await _repository
                .UpdateAcademicYearStateAsync(academicYearId, request, cancellationToken)
                .ConfigureAwait(false);

            await TryAuditAsync("STATE_CHANGE", "mst.AcademicYears", academicYearId, request, cancellationToken).ConfigureAwait(false);
            return updated;
        }

        public Task<IReadOnlyList<SemesterDto>> ListSemestersByYearAsync(
            long academicYearId,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListSemestersByYearAsync(academicYearId, cancellationToken);
        }

        public async Task<long> UpsertSemesterAsync(UpsertSemesterRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureRequired(request.SemesterName, nameof(request.SemesterName));
            if (request.AcademicYearId <= 0)
            {
                throw new ArgumentException("Valid AcademicYearId is required.", nameof(request));
            }

            if (request.SemesterNumber < 1 || request.SemesterNumber > 12)
            {
                throw new ArgumentException("SemesterNumber must be between 1 and 12.", nameof(request));
            }

            if (request.EndDate.Date <= request.StartDate.Date)
            {
                throw new ArgumentException("Semester end date must be after start date.", nameof(request));
            }

            request.SemesterName = request.SemesterName.Trim();
            var id = await _repository.UpsertSemesterAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "mst.Semesters", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<DepartmentDto>> ListDepartmentsAsync(
            bool? activeOnly = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListDepartmentsAsync(activeOnly, searchTerm, cancellationToken);
        }

        public async Task<long> UpsertDepartmentAsync(UpsertDepartmentRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureRequired(request.DepartmentCode, nameof(request.DepartmentCode));
            EnsureRequired(request.DepartmentName, nameof(request.DepartmentName));

            request.DepartmentCode = request.DepartmentCode.Trim().ToUpperInvariant();
            request.DepartmentName = request.DepartmentName.Trim();
            request.ShortName = string.IsNullOrWhiteSpace(request.ShortName) ? null : request.ShortName.Trim().ToUpperInvariant();

            var id = await _repository.UpsertDepartmentAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "mst.Departments", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<ProgramDto>> ListProgramsAsync(
            long? departmentId = null,
            string? degreeLevel = null,
            bool? activeOnly = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListProgramsAsync(departmentId, degreeLevel, activeOnly, searchTerm, cancellationToken);
        }

        public async Task<long> UpsertProgramAsync(UpsertProgramRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.DepartmentId <= 0)
            {
                throw new ArgumentException("Valid DepartmentId is required.", nameof(request));
            }

            EnsureRequired(request.ProgramCode, nameof(request.ProgramCode));
            EnsureRequired(request.ProgramName, nameof(request.ProgramName));

            if (!IsAllowedValue(request.DegreeLevel, MasterEntityConstants.DegreeLevels))
            {
                throw new ArgumentException($"Invalid DegreeLevel '{request.DegreeLevel}'.", nameof(request));
            }

            if (request.DurationYears < 1 || request.DurationYears > 6)
            {
                throw new ArgumentException("DurationYears must be between 1 and 6.", nameof(request));
            }

            if (request.TotalSemesters < 1 || request.TotalSemesters > 12)
            {
                throw new ArgumentException("TotalSemesters must be between 1 and 12.", nameof(request));
            }

            request.ProgramCode = request.ProgramCode.Trim().ToUpperInvariant();
            request.ProgramName = request.ProgramName.Trim();
            request.DegreeLevel = request.DegreeLevel.Trim().ToUpperInvariant();

            var id = await _repository.UpsertProgramAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "mst.Programs", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<CourseDto>> ListCoursesAsync(
            long? departmentId = null,
            long? programId = null,
            int? semesterNumber = null,
            bool? activeOnly = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListCoursesAsync(departmentId, programId, semesterNumber, activeOnly, searchTerm, cancellationToken);
        }

        public async Task<long> UpsertCourseAsync(UpsertCourseRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.DepartmentId <= 0)
            {
                throw new ArgumentException("Valid DepartmentId is required.", nameof(request));
            }

            EnsureRequired(request.CourseCode, nameof(request.CourseCode));
            EnsureRequired(request.CourseTitle, nameof(request.CourseTitle));

            if (!IsAllowedValue(request.CourseType, MasterEntityConstants.CourseTypes))
            {
                throw new ArgumentException($"Invalid CourseType '{request.CourseType}'.", nameof(request));
            }

            if (request.SemesterNumber < 1 || request.SemesterNumber > 12)
            {
                throw new ArgumentException("SemesterNumber must be between 1 and 12.", nameof(request));
            }

            if (request.Credits < 0 || request.Credits > 20)
            {
                throw new ArgumentException("Credits must be between 0 and 20.", nameof(request));
            }

            request.CourseCode = request.CourseCode.Trim().ToUpperInvariant();
            request.CourseTitle = request.CourseTitle.Trim();

            var id = await _repository.UpsertCourseAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "mst.Courses", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<SectionDto>> ListSectionsAsync(
            long? programId = null,
            long? academicYearId = null,
            int? semesterNumber = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListSectionsAsync(programId, academicYearId, semesterNumber, activeOnly, cancellationToken);
        }

        public async Task<long> UpsertSectionAsync(UpsertSectionRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.ProgramId <= 0 || request.AcademicYearId <= 0)
            {
                throw new ArgumentException("Valid ProgramId and AcademicYearId are required.", nameof(request));
            }

            EnsureRequired(request.SectionCode, nameof(request.SectionCode));
            if (request.MaxStrength < 1 || request.MaxStrength > 500)
            {
                throw new ArgumentException("MaxStrength must be between 1 and 500.", nameof(request));
            }

            request.SectionCode = request.SectionCode.Trim().ToUpperInvariant();
            request.BatchLabel = string.IsNullOrWhiteSpace(request.BatchLabel) ? null : request.BatchLabel.Trim();

            var id = await _repository.UpsertSectionAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "mst.Sections", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<RegulationDto>> ListRegulationsAsync(
            long? programId = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListRegulationsAsync(programId, activeOnly, cancellationToken);
        }

        public async Task<long> UpsertRegulationAsync(UpsertRegulationRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.ProgramId <= 0)
            {
                throw new ArgumentException("Valid ProgramId is required.", nameof(request));
            }

            EnsureRequired(request.RegulationCode, nameof(request.RegulationCode));
            EnsureRequired(request.RegulationName, nameof(request.RegulationName));

            if (request.CondonationMinPercent < 0
                || request.CondonationMinPercent > request.MinAttendancePercent
                || request.MinAttendancePercent > 100)
            {
                throw new ArgumentException("Attendance thresholds must satisfy 0 <= CondonationMin <= MinAttendance <= 100.", nameof(request));
            }

            if (request.PassMinTotalPercent < 0 || request.PassMinTotalPercent > 100)
            {
                throw new ArgumentException("PassMinTotalPercent must be between 0 and 100.", nameof(request));
            }

            request.RegulationCode = request.RegulationCode.Trim().ToUpperInvariant();
            request.RegulationName = request.RegulationName.Trim();

            var id = await _repository.UpsertRegulationAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "mst.Regulations", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<GradingSchemeEntryDto>> ListGradingSchemeByRegulationAsync(
            long regulationId,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListGradingSchemeByRegulationAsync(regulationId, cancellationToken);
        }

        public async Task<long> UpsertGradingSchemeEntryAsync(
            UpsertGradingSchemeEntryRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.RegulationId <= 0)
            {
                throw new ArgumentException("Valid RegulationId is required.", nameof(request));
            }

            EnsureRequired(request.GradeLetter, nameof(request.GradeLetter));
            if (request.MinPercent < 0 || request.MinPercent > request.MaxPercent || request.MaxPercent > 100)
            {
                throw new ArgumentException("Percentage band must satisfy 0 <= MinPercent <= MaxPercent <= 100.", nameof(request));
            }

            if (request.GradePoint < 0 || request.GradePoint > 10)
            {
                throw new ArgumentException("GradePoint must be between 0 and 10.", nameof(request));
            }

            request.GradeLetter = request.GradeLetter.Trim().ToUpperInvariant();

            var existingBands = await _repository
                .ListGradingSchemeByRegulationAsync(request.RegulationId, cancellationToken)
                .ConfigureAwait(false);

            foreach (var band in existingBands)
            {
                var isSameRecord = (request.GradingSchemeEntryId.HasValue && band.GradingSchemeEntryId == request.GradingSchemeEntryId.Value)
                    || string.Equals(band.GradeLetter, request.GradeLetter, StringComparison.OrdinalIgnoreCase);

                if (isSameRecord)
                {
                    continue;
                }

                // Prevent overlapping score bands inside the same regulation so SGPA/CGPA mapping stays deterministic.
                var overlaps = request.MinPercent <= band.MaxPercent && band.MinPercent <= request.MaxPercent;
                if (overlaps)
                {
                    throw new InvalidOperationException(
                        $"Percentage band {request.MinPercent:0.##}-{request.MaxPercent:0.##} overlaps existing grade '{band.GradeLetter}' ({band.MinPercent:0.##}-{band.MaxPercent:0.##}).");
                }
            }

            var id = await _repository.UpsertGradingSchemeEntryAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "mst.GradingSchemeEntries", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<FeeHeadDto>> ListFeeHeadsAsync(
            string? category = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListFeeHeadsAsync(category, activeOnly, cancellationToken);
        }

        public async Task<long> UpsertFeeHeadAsync(UpsertFeeHeadRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureRequired(request.FeeHeadCode, nameof(request.FeeHeadCode));
            EnsureRequired(request.FeeHeadName, nameof(request.FeeHeadName));

            if (!IsAllowedValue(request.Category, MasterEntityConstants.FeeHeadCategories))
            {
                throw new ArgumentException($"Invalid FeeHead Category '{request.Category}'.", nameof(request));
            }

            request.FeeHeadCode = request.FeeHeadCode.Trim().ToUpperInvariant();
            request.FeeHeadName = request.FeeHeadName.Trim();

            var id = await _repository.UpsertFeeHeadAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "mst.FeeHeads", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<HolidayDto>> ListHolidaysAsync(
            long? academicYearId = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            return _repository.ListHolidaysAsync(academicYearId, activeOnly, cancellationToken);
        }

        public async Task<long> UpsertHolidayAsync(UpsertHolidayRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (request.AcademicYearId <= 0)
            {
                throw new ArgumentException("Valid AcademicYearId is required.", nameof(request));
            }

            EnsureRequired(request.HolidayName, nameof(request.HolidayName));
            if (!IsAllowedValue(request.HolidayType, MasterEntityConstants.HolidayTypes))
            {
                throw new ArgumentException($"Invalid HolidayType '{request.HolidayType}'.", nameof(request));
            }

            request.HolidayName = request.HolidayName.Trim();

            var id = await _repository.UpsertHolidayAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT", "mst.Holidays", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        private async Task TryAuditAsync(
            string action,
            string entityName,
            long entityId,
            object payload,
            CancellationToken cancellationToken)
        {
            if (_auditService == null)
            {
                return;
            }

            await _auditService.WriteAsync(
                new AuditLogWriteRequest
                {
                    UserId = _currentUser?.UserId,
                    Action = action,
                    EntityName = entityName,
                    EntityId = entityId.ToString(CultureInfo.InvariantCulture),
                    NewValuesJson = JsonSerializer.Serialize(payload),
                    IpAddress = _currentUser?.IpAddress,
                    CorrelationId = _currentUser?.CorrelationId
                },
                cancellationToken).ConfigureAwait(false);
        }

        private static void EnsureRequired(string? value, string paramName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"{paramName} is required.", paramName);
            }
        }

        private static bool IsAllowedValue(string? candidate, IEnumerable<string> allowedValues)
        {
            return !string.IsNullOrWhiteSpace(candidate)
                && allowedValues.Any(v => string.Equals(v, candidate.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }
}
