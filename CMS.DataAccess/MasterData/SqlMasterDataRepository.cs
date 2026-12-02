// Author: Anushka
// Date: 2026-12-02
// Purpose: ADO.NET repository executing mst.usp_MST_* stored procedures via ISqlHelper.

using System.Data;
using CMS.DataAccess.Core;
using CMS.Models.MasterData;
using Microsoft.Data.SqlClient;

namespace CMS.DataAccess.MasterData
{
    public sealed class SqlMasterDataRepository : IMasterDataRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlMasterDataRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<InstitutionProfileDto?> GetInstitutionProfileAsync(CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteSingleAsync(
                "mst.usp_MST_InstitutionProfile_Get",
                static reader => new InstitutionProfileDto
                {
                    InstitutionId = reader.GetInt64(reader.GetOrdinal("InstitutionId")),
                    InstitutionCode = reader.GetString(reader.GetOrdinal("InstitutionCode")),
                    InstitutionName = reader.GetString(reader.GetOrdinal("InstitutionName")),
                    ShortName = GetNullableString(reader, "ShortName"),
                    AffiliationNo = GetNullableString(reader, "AffiliationNo"),
                    AicteCode = GetNullableString(reader, "AicteCode"),
                    WebsiteUrl = GetNullableString(reader, "WebsiteUrl"),
                    Email = GetNullableString(reader, "Email"),
                    Phone = GetNullableString(reader, "Phone"),
                    AddressLine1 = GetNullableString(reader, "AddressLine1"),
                    City = GetNullableString(reader, "City"),
                    State = GetNullableString(reader, "State"),
                    PinCode = GetNullableString(reader, "PinCode"),
                    LogoRelativePath = GetNullableString(reader, "LogoRelativePath"),
                    DefaultCurrency = reader.GetString(reader.GetOrdinal("DefaultCurrency")),
                    DateDisplayFormat = reader.GetString(reader.GetOrdinal("DateDisplayFormat")),
                    UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
                },
                null,
                cancellationToken);
        }

        public Task<long> UpsertInstitutionProfileAsync(
            UpsertInstitutionProfileRequest request,
            long? updatedByUserId,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputString("@InstitutionCode", request.InstitutionCode, 32),
                SqlParameterHelper.InputString("@InstitutionName", request.InstitutionName, 200),
                SqlParameterHelper.InputString("@ShortName", request.ShortName, 64),
                SqlParameterHelper.InputString("@AffiliationNo", request.AffiliationNo, 64),
                SqlParameterHelper.InputString("@AicteCode", request.AicteCode, 64),
                SqlParameterHelper.InputString("@WebsiteUrl", request.WebsiteUrl, 256),
                SqlParameterHelper.InputString("@Email", request.Email, 256),
                SqlParameterHelper.InputString("@Phone", request.Phone, 32),
                SqlParameterHelper.InputString("@AddressLine1", request.AddressLine1, 256),
                SqlParameterHelper.InputString("@City", request.City, 100),
                SqlParameterHelper.InputString("@State", request.State, 100),
                SqlParameterHelper.InputString("@PinCode", request.PinCode, 16),
                SqlParameterHelper.InputString("@LogoRelativePath", request.LogoRelativePath, 260),
                SqlParameterHelper.InputString("@DefaultCurrency", request.DefaultCurrency, 8),
                SqlParameterHelper.InputString("@DateDisplayFormat", request.DateDisplayFormat, 32),
                SqlParameterHelper.InputBigInt("@UpdatedByUserId", updatedByUserId)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("mst.usp_MST_InstitutionProfile_Upsert", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<AcademicYearDto>> ListAcademicYearsAsync(
            string? lifecycleState = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@LifecycleState", NormalizeFilter(lifecycleState), 32)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "mst.usp_MST_AcademicYear_List",
                static reader => new AcademicYearDto
                {
                    AcademicYearId = reader.GetInt64(reader.GetOrdinal("AcademicYearId")),
                    YearCode = reader.GetString(reader.GetOrdinal("YearCode")),
                    YearName = reader.GetString(reader.GetOrdinal("YearName")),
                    StartDate = reader.GetDateTime(reader.GetOrdinal("StartDate")),
                    EndDate = reader.GetDateTime(reader.GetOrdinal("EndDate")),
                    LifecycleState = reader.GetString(reader.GetOrdinal("LifecycleState")),
                    IsCurrentDefault = reader.GetBoolean(reader.GetOrdinal("IsCurrentDefault")),
                    CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                    UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        public Task<long> UpsertAcademicYearAsync(UpsertAcademicYearRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.InputString("@YearCode", request.YearCode, 32),
                SqlParameterHelper.InputString("@YearName", request.YearName, 100),
                SqlParameterHelper.Input("@StartDate", SqlDbType.Date, request.StartDate.Date),
                SqlParameterHelper.Input("@EndDate", SqlDbType.Date, request.EndDate.Date),
                SqlParameterHelper.InputString("@LifecycleState", request.LifecycleState, 32),
                SqlParameterHelper.InputBool("@IsCurrentDefault", request.IsCurrentDefault)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("mst.usp_MST_AcademicYear_Upsert", parameters, cancellationToken);
        }

        public Task<int> UpdateAcademicYearStateAsync(
            long academicYearId,
            UpdateAcademicYearStateRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputString("@LifecycleState", request.LifecycleState, 32),
                SqlParameterHelper.InputBool("@IsCurrentDefault", request.IsCurrentDefault)
            };

            return _sqlHelper.ExecuteScalarAsync<int>("mst.usp_MST_AcademicYear_UpdateState", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<SemesterDto>> ListSemestersByYearAsync(long academicYearId, CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "mst.usp_MST_Semester_ListByYear",
                static reader => new SemesterDto
                {
                    SemesterId = reader.GetInt64(reader.GetOrdinal("SemesterId")),
                    AcademicYearId = reader.GetInt64(reader.GetOrdinal("AcademicYearId")),
                    SemesterNumber = reader.GetInt32(reader.GetOrdinal("SemesterNumber")),
                    SemesterName = reader.GetString(reader.GetOrdinal("SemesterName")),
                    StartDate = reader.GetDateTime(reader.GetOrdinal("StartDate")),
                    EndDate = reader.GetDateTime(reader.GetOrdinal("EndDate")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
                },
                parameters,
                cancellationToken);
        }

        public Task<long> UpsertSemesterAsync(UpsertSemesterRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@SemesterId", request.SemesterId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.InputInt("@SemesterNumber", request.SemesterNumber),
                SqlParameterHelper.InputString("@SemesterName", request.SemesterName, 64),
                SqlParameterHelper.Input("@StartDate", SqlDbType.Date, request.StartDate.Date),
                SqlParameterHelper.Input("@EndDate", SqlDbType.Date, request.EndDate.Date),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("mst.usp_MST_Semester_Upsert", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<DepartmentDto>> ListDepartmentsAsync(
            bool? activeOnly = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly),
                SqlParameterHelper.InputString("@SearchTerm", NormalizeFilter(searchTerm), 100)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "mst.usp_MST_Department_List",
                static reader => new DepartmentDto
                {
                    DepartmentId = reader.GetInt64(reader.GetOrdinal("DepartmentId")),
                    DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                    DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                    ShortName = GetNullableString(reader, "ShortName"),
                    IsAcademic = reader.GetBoolean(reader.GetOrdinal("IsAcademic")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                    CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                    UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        public Task<long> UpsertDepartmentAsync(UpsertDepartmentRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@DepartmentId", request.DepartmentId),
                SqlParameterHelper.InputString("@DepartmentCode", request.DepartmentCode, 32),
                SqlParameterHelper.InputString("@DepartmentName", request.DepartmentName, 150),
                SqlParameterHelper.InputString("@ShortName", request.ShortName, 32),
                SqlParameterHelper.InputBool("@IsAcademic", request.IsAcademic),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("mst.usp_MST_Department_Upsert", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<ProgramDto>> ListProgramsAsync(
            long? departmentId = null,
            string? degreeLevel = null,
            bool? activeOnly = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputString("@DegreeLevel", NormalizeFilter(degreeLevel), 16),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly),
                SqlParameterHelper.InputString("@SearchTerm", NormalizeFilter(searchTerm), 100)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "mst.usp_MST_Program_List",
                static reader => new ProgramDto
                {
                    ProgramId = reader.GetInt64(reader.GetOrdinal("ProgramId")),
                    DepartmentId = reader.GetInt64(reader.GetOrdinal("DepartmentId")),
                    DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                    DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                    ProgramCode = reader.GetString(reader.GetOrdinal("ProgramCode")),
                    ProgramName = reader.GetString(reader.GetOrdinal("ProgramName")),
                    DegreeLevel = reader.GetString(reader.GetOrdinal("DegreeLevel")),
                    DurationYears = reader.GetInt32(reader.GetOrdinal("DurationYears")),
                    TotalSemesters = reader.GetInt32(reader.GetOrdinal("TotalSemesters")),
                    IntakeCapacity = reader.GetInt32(reader.GetOrdinal("IntakeCapacity")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                    CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                    UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        public Task<long> UpsertProgramAsync(UpsertProgramRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@ProgramId", request.ProgramId),
                SqlParameterHelper.InputBigInt("@DepartmentId", request.DepartmentId),
                SqlParameterHelper.InputString("@ProgramCode", request.ProgramCode, 32),
                SqlParameterHelper.InputString("@ProgramName", request.ProgramName, 150),
                SqlParameterHelper.InputString("@DegreeLevel", request.DegreeLevel, 16),
                SqlParameterHelper.InputInt("@DurationYears", request.DurationYears),
                SqlParameterHelper.InputInt("@TotalSemesters", request.TotalSemesters),
                SqlParameterHelper.InputInt("@IntakeCapacity", request.IntakeCapacity),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("mst.usp_MST_Program_Upsert", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<CourseDto>> ListCoursesAsync(
            long? departmentId = null,
            long? programId = null,
            int? semesterNumber = null,
            bool? activeOnly = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputBigInt("@ProgramId", programId),
                SqlParameterHelper.InputInt("@SemesterNumber", semesterNumber),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly),
                SqlParameterHelper.InputString("@SearchTerm", NormalizeFilter(searchTerm), 100)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "mst.usp_MST_Course_List",
                static reader => new CourseDto
                {
                    CourseId = reader.GetInt64(reader.GetOrdinal("CourseId")),
                    DepartmentId = reader.GetInt64(reader.GetOrdinal("DepartmentId")),
                    DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                    ProgramId = GetNullableInt64(reader, "ProgramId"),
                    ProgramCode = GetNullableString(reader, "ProgramCode"),
                    CourseCode = reader.GetString(reader.GetOrdinal("CourseCode")),
                    CourseTitle = reader.GetString(reader.GetOrdinal("CourseTitle")),
                    CourseType = reader.GetString(reader.GetOrdinal("CourseType")),
                    SemesterNumber = reader.GetInt32(reader.GetOrdinal("SemesterNumber")),
                    Credits = reader.GetDecimal(reader.GetOrdinal("Credits")),
                    MaxInternalMarks = reader.GetInt32(reader.GetOrdinal("MaxInternalMarks")),
                    MaxExternalMarks = reader.GetInt32(reader.GetOrdinal("MaxExternalMarks")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
                },
                parameters,
                cancellationToken);
        }

        public Task<long> UpsertCourseAsync(UpsertCourseRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@CourseId", request.CourseId),
                SqlParameterHelper.InputBigInt("@DepartmentId", request.DepartmentId),
                SqlParameterHelper.InputBigInt("@ProgramId", request.ProgramId),
                SqlParameterHelper.InputString("@CourseCode", request.CourseCode, 32),
                SqlParameterHelper.InputString("@CourseTitle", request.CourseTitle, 200),
                SqlParameterHelper.InputString("@CourseType", request.CourseType, 24),
                SqlParameterHelper.InputInt("@SemesterNumber", request.SemesterNumber),
                InputDecimal("@Credits", request.Credits, 4, 2),
                SqlParameterHelper.InputInt("@MaxInternalMarks", request.MaxInternalMarks),
                SqlParameterHelper.InputInt("@MaxExternalMarks", request.MaxExternalMarks),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("mst.usp_MST_Course_Upsert", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<SectionDto>> ListSectionsAsync(
            long? programId = null,
            long? academicYearId = null,
            int? semesterNumber = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@ProgramId", programId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputInt("@SemesterNumber", semesterNumber),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "mst.usp_MST_Section_List",
                static reader => new SectionDto
                {
                    SectionId = reader.GetInt64(reader.GetOrdinal("SectionId")),
                    ProgramId = reader.GetInt64(reader.GetOrdinal("ProgramId")),
                    ProgramCode = reader.GetString(reader.GetOrdinal("ProgramCode")),
                    ProgramName = reader.GetString(reader.GetOrdinal("ProgramName")),
                    AcademicYearId = reader.GetInt64(reader.GetOrdinal("AcademicYearId")),
                    YearCode = reader.GetString(reader.GetOrdinal("YearCode")),
                    SemesterNumber = reader.GetInt32(reader.GetOrdinal("SemesterNumber")),
                    SectionCode = reader.GetString(reader.GetOrdinal("SectionCode")),
                    BatchLabel = GetNullableString(reader, "BatchLabel"),
                    MaxStrength = reader.GetInt32(reader.GetOrdinal("MaxStrength")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
                },
                parameters,
                cancellationToken);
        }

        public Task<long> UpsertSectionAsync(UpsertSectionRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@SectionId", request.SectionId),
                SqlParameterHelper.InputBigInt("@ProgramId", request.ProgramId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.InputInt("@SemesterNumber", request.SemesterNumber),
                SqlParameterHelper.InputString("@SectionCode", request.SectionCode, 32),
                SqlParameterHelper.InputString("@BatchLabel", request.BatchLabel, 32),
                SqlParameterHelper.InputInt("@MaxStrength", request.MaxStrength),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("mst.usp_MST_Section_Upsert", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<RegulationDto>> ListRegulationsAsync(
            long? programId = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@ProgramId", programId),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "mst.usp_MST_Regulation_List",
                static reader => new RegulationDto
                {
                    RegulationId = reader.GetInt64(reader.GetOrdinal("RegulationId")),
                    ProgramId = reader.GetInt64(reader.GetOrdinal("ProgramId")),
                    ProgramCode = reader.GetString(reader.GetOrdinal("ProgramCode")),
                    ProgramName = reader.GetString(reader.GetOrdinal("ProgramName")),
                    RegulationCode = reader.GetString(reader.GetOrdinal("RegulationCode")),
                    RegulationName = reader.GetString(reader.GetOrdinal("RegulationName")),
                    EffectiveFromYear = reader.GetInt32(reader.GetOrdinal("EffectiveFromYear")),
                    MinAttendancePercent = reader.GetDecimal(reader.GetOrdinal("MinAttendancePercent")),
                    CondonationMinPercent = reader.GetDecimal(reader.GetOrdinal("CondonationMinPercent")),
                    PassMinTotalPercent = reader.GetDecimal(reader.GetOrdinal("PassMinTotalPercent")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
                },
                parameters,
                cancellationToken);
        }

        public Task<long> UpsertRegulationAsync(UpsertRegulationRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@RegulationId", request.RegulationId),
                SqlParameterHelper.InputBigInt("@ProgramId", request.ProgramId),
                SqlParameterHelper.InputString("@RegulationCode", request.RegulationCode, 32),
                SqlParameterHelper.InputString("@RegulationName", request.RegulationName, 150),
                SqlParameterHelper.InputInt("@EffectiveFromYear", request.EffectiveFromYear),
                InputDecimal("@MinAttendancePercent", request.MinAttendancePercent, 5, 2),
                InputDecimal("@CondonationMinPercent", request.CondonationMinPercent, 5, 2),
                InputDecimal("@PassMinTotalPercent", request.PassMinTotalPercent, 5, 2),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("mst.usp_MST_Regulation_Upsert", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<GradingSchemeEntryDto>> ListGradingSchemeByRegulationAsync(
            long regulationId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@RegulationId", regulationId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "mst.usp_MST_GradingScheme_ListByRegulation",
                static reader => new GradingSchemeEntryDto
                {
                    GradingSchemeEntryId = reader.GetInt64(reader.GetOrdinal("GradingSchemeEntryId")),
                    RegulationId = reader.GetInt64(reader.GetOrdinal("RegulationId")),
                    GradeLetter = reader.GetString(reader.GetOrdinal("GradeLetter")),
                    GradePoint = reader.GetDecimal(reader.GetOrdinal("GradePoint")),
                    MinPercent = reader.GetDecimal(reader.GetOrdinal("MinPercent")),
                    MaxPercent = reader.GetDecimal(reader.GetOrdinal("MaxPercent")),
                    IsPassGrade = reader.GetBoolean(reader.GetOrdinal("IsPassGrade")),
                    Description = GetNullableString(reader, "Description")
                },
                parameters,
                cancellationToken);
        }

        public Task<long> UpsertGradingSchemeEntryAsync(
            UpsertGradingSchemeEntryRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@GradingSchemeEntryId", request.GradingSchemeEntryId),
                SqlParameterHelper.InputBigInt("@RegulationId", request.RegulationId),
                SqlParameterHelper.InputString("@GradeLetter", request.GradeLetter, 8),
                InputDecimal("@GradePoint", request.GradePoint, 4, 2),
                InputDecimal("@MinPercent", request.MinPercent, 5, 2),
                InputDecimal("@MaxPercent", request.MaxPercent, 5, 2),
                SqlParameterHelper.InputBool("@IsPassGrade", request.IsPassGrade),
                SqlParameterHelper.InputString("@Description", request.Description, 64)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("mst.usp_MST_GradingScheme_Upsert", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<FeeHeadDto>> ListFeeHeadsAsync(
            string? category = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@Category", NormalizeFilter(category), 32),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "mst.usp_MST_FeeHead_List",
                static reader => new FeeHeadDto
                {
                    FeeHeadId = reader.GetInt64(reader.GetOrdinal("FeeHeadId")),
                    FeeHeadCode = reader.GetString(reader.GetOrdinal("FeeHeadCode")),
                    FeeHeadName = reader.GetString(reader.GetOrdinal("FeeHeadName")),
                    Category = reader.GetString(reader.GetOrdinal("Category")),
                    IsRefundable = reader.GetBoolean(reader.GetOrdinal("IsRefundable")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
                },
                parameters,
                cancellationToken);
        }

        public Task<long> UpsertFeeHeadAsync(UpsertFeeHeadRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@FeeHeadId", request.FeeHeadId),
                SqlParameterHelper.InputString("@FeeHeadCode", request.FeeHeadCode, 32),
                SqlParameterHelper.InputString("@FeeHeadName", request.FeeHeadName, 128),
                SqlParameterHelper.InputString("@Category", request.Category, 32),
                SqlParameterHelper.InputBool("@IsRefundable", request.IsRefundable),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("mst.usp_MST_FeeHead_Upsert", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<HolidayDto>> ListHolidaysAsync(
            long? academicYearId = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "mst.usp_MST_Holiday_List",
                static reader => new HolidayDto
                {
                    HolidayId = reader.GetInt64(reader.GetOrdinal("HolidayId")),
                    AcademicYearId = reader.GetInt64(reader.GetOrdinal("AcademicYearId")),
                    YearCode = reader.GetString(reader.GetOrdinal("YearCode")),
                    HolidayDate = reader.GetDateTime(reader.GetOrdinal("HolidayDate")),
                    HolidayName = reader.GetString(reader.GetOrdinal("HolidayName")),
                    HolidayType = reader.GetString(reader.GetOrdinal("HolidayType")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
                },
                parameters,
                cancellationToken);
        }

        public Task<long> UpsertHolidayAsync(UpsertHolidayRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@HolidayId", request.HolidayId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.Input("@HolidayDate", SqlDbType.Date, request.HolidayDate.Date),
                SqlParameterHelper.InputString("@HolidayName", request.HolidayName, 150),
                SqlParameterHelper.InputString("@HolidayType", request.HolidayType, 32),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("mst.usp_MST_Holiday_Upsert", parameters, cancellationToken);
        }

        private static SqlParameter InputDecimal(string name, decimal value, byte precision, byte scale)
        {
            return new SqlParameter(name, SqlDbType.Decimal)
            {
                Precision = precision,
                Scale = scale,
                Direction = ParameterDirection.Input,
                Value = value
            };
        }

        private static string? NormalizeFilter(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static string? GetNullableString(SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetString(ordinal);
        }

        private static long? GetNullableInt64(SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetInt64(ordinal);
        }
    }
}
