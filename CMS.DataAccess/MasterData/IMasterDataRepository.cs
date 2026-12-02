// Author: Anushka
// Date: 2026-12-02
// Purpose: Repository abstraction for Module 02 Master Data stored procedure operations.

using CMS.Models.MasterData;

namespace CMS.DataAccess.MasterData
{
    public interface IMasterDataRepository
    {
        Task<InstitutionProfileDto?> GetInstitutionProfileAsync(CancellationToken cancellationToken = default);
        Task<long> UpsertInstitutionProfileAsync(UpsertInstitutionProfileRequest request, long? updatedByUserId, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<AcademicYearDto>> ListAcademicYearsAsync(string? lifecycleState = null, CancellationToken cancellationToken = default);
        Task<long> UpsertAcademicYearAsync(UpsertAcademicYearRequest request, CancellationToken cancellationToken = default);
        Task<int> UpdateAcademicYearStateAsync(long academicYearId, UpdateAcademicYearStateRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SemesterDto>> ListSemestersByYearAsync(long academicYearId, CancellationToken cancellationToken = default);
        Task<long> UpsertSemesterAsync(UpsertSemesterRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<DepartmentDto>> ListDepartmentsAsync(bool? activeOnly = null, string? searchTerm = null, CancellationToken cancellationToken = default);
        Task<long> UpsertDepartmentAsync(UpsertDepartmentRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<ProgramDto>> ListProgramsAsync(long? departmentId = null, string? degreeLevel = null, bool? activeOnly = null, string? searchTerm = null, CancellationToken cancellationToken = default);
        Task<long> UpsertProgramAsync(UpsertProgramRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<CourseDto>> ListCoursesAsync(long? departmentId = null, long? programId = null, int? semesterNumber = null, bool? activeOnly = null, string? searchTerm = null, CancellationToken cancellationToken = default);
        Task<long> UpsertCourseAsync(UpsertCourseRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<SectionDto>> ListSectionsAsync(long? programId = null, long? academicYearId = null, int? semesterNumber = null, bool? activeOnly = null, CancellationToken cancellationToken = default);
        Task<long> UpsertSectionAsync(UpsertSectionRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<RegulationDto>> ListRegulationsAsync(long? programId = null, bool? activeOnly = null, CancellationToken cancellationToken = default);
        Task<long> UpsertRegulationAsync(UpsertRegulationRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<GradingSchemeEntryDto>> ListGradingSchemeByRegulationAsync(long regulationId, CancellationToken cancellationToken = default);
        Task<long> UpsertGradingSchemeEntryAsync(UpsertGradingSchemeEntryRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<FeeHeadDto>> ListFeeHeadsAsync(string? category = null, bool? activeOnly = null, CancellationToken cancellationToken = default);
        Task<long> UpsertFeeHeadAsync(UpsertFeeHeadRequest request, CancellationToken cancellationToken = default);

        Task<IReadOnlyList<HolidayDto>> ListHolidaysAsync(long? academicYearId = null, bool? activeOnly = null, CancellationToken cancellationToken = default);
        Task<long> UpsertHolidayAsync(UpsertHolidayRequest request, CancellationToken cancellationToken = default);
    }
}
