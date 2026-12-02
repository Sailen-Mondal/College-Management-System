// Author: Anushka
// Date: 2026-12-02
// Purpose: ADO.NET repository executing fac.usp_FAC_* stored procedures via ISqlHelper (FR-FAC-01..06).

using System.Data;
using CMS.DataAccess.Core;
using CMS.Models.Faculty;
using Microsoft.Data.SqlClient;

namespace CMS.DataAccess.Faculty
{
    public sealed class SqlFacultyRepository : IFacultyRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlFacultyRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<IReadOnlyList<FacultyProfileDto>> ListProfilesAsync(
            long? departmentId = null,
            string? designation = null,
            string? employmentStatus = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputString("@Designation", NormalizeFilter(designation), 80),
                SqlParameterHelper.InputString("@EmploymentStatus", NormalizeFilter(employmentStatus), 24),
                SqlParameterHelper.InputString("@SearchTerm", NormalizeFilter(searchTerm), 100)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "fac.usp_FAC_FacultyProfile_List",
                MapProfile,
                parameters,
                cancellationToken);
        }

        public Task<FacultyProfileDto?> GetProfileByIdAsync(
            long? facultyId = null,
            long? userId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@FacultyId", facultyId),
                SqlParameterHelper.InputBigInt("@UserId", userId)
            };

            return _sqlHelper.ExecuteSingleAsync(
                "fac.usp_FAC_FacultyProfile_GetById",
                MapProfile,
                parameters,
                cancellationToken);
        }

        public async Task<long> UpsertProfileAsync(
            UpsertFacultyProfileRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@FacultyId", request.FacultyId),
                SqlParameterHelper.InputBigInt("@UserId", request.UserId),
                SqlParameterHelper.InputBigInt("@DepartmentId", request.DepartmentId),
                SqlParameterHelper.InputString("@EmployeeCode", request.EmployeeCode, 32),
                SqlParameterHelper.InputString("@FirstName", request.FirstName, 80),
                SqlParameterHelper.InputString("@LastName", request.LastName, 80),
                SqlParameterHelper.InputString("@Email", request.Email, 256),
                SqlParameterHelper.InputString("@Phone", request.Phone, 24),
                SqlParameterHelper.InputString("@Gender", request.Gender, 20),
                InputDate("@DateOfBirth", request.DateOfBirth),
                SqlParameterHelper.Input("@DateOfJoining", SqlDbType.Date, request.DateOfJoining.Date),
                SqlParameterHelper.InputString("@Designation", request.Designation, 80),
                SqlParameterHelper.InputString("@EmploymentType", request.EmploymentType, 32),
                SqlParameterHelper.InputString("@Qualification", request.Qualification, 200),
                SqlParameterHelper.InputString("@Specialization", request.Specialization, 200),
                InputDecimal("@ExperienceYears", request.ExperienceYears, 4, 1),
                SqlParameterHelper.InputInt("@MaxWeeklyHours", request.MaxWeeklyHours),
                SqlParameterHelper.InputBool("@IsHod", request.IsHod),
                SqlParameterHelper.InputString("@EmploymentStatus", request.EmploymentStatus, 24),
                SqlParameterHelper.InputString("@OfficeRoom", request.OfficeRoom, 64)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<long>("fac.usp_FAC_FacultyProfile_Upsert", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public Task<IReadOnlyList<SubjectAllocationDto>> ListSubjectAllocationsAsync(
            long? facultyId = null,
            long? departmentId = null,
            long? academicYearId = null,
            int? semesterNumber = null,
            long? sectionId = null,
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@FacultyId", facultyId),
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputInt("@SemesterNumber", semesterNumber),
                SqlParameterHelper.InputBigInt("@SectionId", sectionId),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "fac.usp_FAC_SubjectAllocation_List",
                static reader => new SubjectAllocationDto
                {
                    SubjectAllocationId = reader.GetInt64(reader.GetOrdinal("SubjectAllocationId")),
                    FacultyId = reader.GetInt64(reader.GetOrdinal("FacultyId")),
                    EmployeeCode = reader.GetString(reader.GetOrdinal("EmployeeCode")),
                    FacultyName = reader.GetString(reader.GetOrdinal("FacultyName")),
                    Designation = reader.GetString(reader.GetOrdinal("Designation")),
                    DepartmentId = reader.GetInt64(reader.GetOrdinal("DepartmentId")),
                    DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                    CourseId = reader.GetInt64(reader.GetOrdinal("CourseId")),
                    CourseCode = reader.GetString(reader.GetOrdinal("CourseCode")),
                    CourseTitle = reader.GetString(reader.GetOrdinal("CourseTitle")),
                    CourseType = reader.GetString(reader.GetOrdinal("CourseType")),
                    Credits = reader.GetDecimal(reader.GetOrdinal("Credits")),
                    SectionId = reader.GetInt64(reader.GetOrdinal("SectionId")),
                    SectionCode = reader.GetString(reader.GetOrdinal("SectionCode")),
                    ProgramCode = reader.GetString(reader.GetOrdinal("ProgramCode")),
                    AcademicYearId = reader.GetInt64(reader.GetOrdinal("AcademicYearId")),
                    YearCode = reader.GetString(reader.GetOrdinal("YearCode")),
                    SemesterId = GetNullableInt64(reader, "SemesterId"),
                    SemesterNumber = reader.GetInt32(reader.GetOrdinal("SemesterNumber")),
                    RoleType = reader.GetString(reader.GetOrdinal("RoleType")),
                    WeeklyHours = reader.GetDecimal(reader.GetOrdinal("WeeklyHours")),
                    AllocatedByUserId = GetNullableInt64(reader, "AllocatedByUserId"),
                    Remarks = GetNullableString(reader, "Remarks"),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                    CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                    UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        public async Task<long> UpsertSubjectAllocationAsync(
            UpsertSubjectAllocationRequest request,
            long? allocatedByUserId,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@SubjectAllocationId", request.SubjectAllocationId),
                SqlParameterHelper.InputBigInt("@FacultyId", request.FacultyId),
                SqlParameterHelper.InputBigInt("@CourseId", request.CourseId),
                SqlParameterHelper.InputBigInt("@SectionId", request.SectionId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.InputBigInt("@SemesterId", request.SemesterId),
                SqlParameterHelper.InputInt("@SemesterNumber", request.SemesterNumber),
                SqlParameterHelper.InputString("@RoleType", request.RoleType, 24),
                InputDecimal("@WeeklyHours", request.WeeklyHours, 4, 1),
                SqlParameterHelper.InputBigInt("@AllocatedByUserId", allocatedByUserId),
                SqlParameterHelper.InputString("@Remarks", request.Remarks, 300),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<long>("fac.usp_FAC_SubjectAllocation_Upsert", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public Task<int> UpdateSubjectAllocationStatusAsync(
            long subjectAllocationId,
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@SubjectAllocationId", subjectAllocationId),
                SqlParameterHelper.InputBool("@IsActive", isActive)
            };

            return _sqlHelper.ExecuteScalarAsync<int>("fac.usp_FAC_SubjectAllocation_Deactivate", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<LeaveTypeDto>> ListLeaveTypesAsync(
            bool? activeOnly = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "fac.usp_FAC_LeaveType_List",
                static reader => new LeaveTypeDto
                {
                    LeaveTypeId = reader.GetInt64(reader.GetOrdinal("LeaveTypeId")),
                    LeaveCode = reader.GetString(reader.GetOrdinal("LeaveCode")),
                    LeaveName = reader.GetString(reader.GetOrdinal("LeaveName")),
                    DefaultAnnualQuota = reader.GetDecimal(reader.GetOrdinal("DefaultAnnualQuota")),
                    IsPaid = reader.GetBoolean(reader.GetOrdinal("IsPaid")),
                    AllowCarryForward = reader.GetBoolean(reader.GetOrdinal("AllowCarryForward")),
                    MaxConsecutiveDays = reader.GetInt32(reader.GetOrdinal("MaxConsecutiveDays")),
                    RequiresDocument = reader.GetBoolean(reader.GetOrdinal("RequiresDocument")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                    CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        public async Task<long> UpsertLeaveTypeAsync(
            UpsertLeaveTypeRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@LeaveTypeId", request.LeaveTypeId),
                SqlParameterHelper.InputString("@LeaveCode", request.LeaveCode, 16),
                SqlParameterHelper.InputString("@LeaveName", request.LeaveName, 80),
                InputDecimal("@DefaultAnnualQuota", request.DefaultAnnualQuota, 5, 1),
                SqlParameterHelper.InputBool("@IsPaid", request.IsPaid),
                SqlParameterHelper.InputBool("@AllowCarryForward", request.AllowCarryForward),
                SqlParameterHelper.InputInt("@MaxConsecutiveDays", request.MaxConsecutiveDays),
                SqlParameterHelper.InputBool("@RequiresDocument", request.RequiresDocument),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<long>("fac.usp_FAC_LeaveType_Upsert", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public Task<IReadOnlyList<LeaveBalanceDto>> ListLeaveBalancesAsync(
            long? facultyId = null,
            long? academicYearId = null,
            long? departmentId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@FacultyId", facultyId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "fac.usp_FAC_LeaveBalance_ListByFaculty",
                static reader => new LeaveBalanceDto
                {
                    LeaveBalanceId = reader.GetInt64(reader.GetOrdinal("LeaveBalanceId")),
                    FacultyId = reader.GetInt64(reader.GetOrdinal("FacultyId")),
                    EmployeeCode = reader.GetString(reader.GetOrdinal("EmployeeCode")),
                    FacultyName = reader.GetString(reader.GetOrdinal("FacultyName")),
                    DepartmentId = reader.GetInt64(reader.GetOrdinal("DepartmentId")),
                    DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                    AcademicYearId = reader.GetInt64(reader.GetOrdinal("AcademicYearId")),
                    YearCode = reader.GetString(reader.GetOrdinal("YearCode")),
                    LeaveTypeId = reader.GetInt64(reader.GetOrdinal("LeaveTypeId")),
                    LeaveCode = reader.GetString(reader.GetOrdinal("LeaveCode")),
                    LeaveName = reader.GetString(reader.GetOrdinal("LeaveName")),
                    IsPaid = reader.GetBoolean(reader.GetOrdinal("IsPaid")),
                    AllocatedDays = reader.GetDecimal(reader.GetOrdinal("AllocatedDays")),
                    CarriedForwardDays = reader.GetDecimal(reader.GetOrdinal("CarriedForwardDays")),
                    UsedDays = reader.GetDecimal(reader.GetOrdinal("UsedDays")),
                    PendingDays = reader.GetDecimal(reader.GetOrdinal("PendingDays")),
                    RemainingDays = reader.GetDecimal(reader.GetOrdinal("RemainingDays")),
                    UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        public async Task<long> UpsertLeaveBalanceAsync(
            UpsertLeaveBalanceRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@FacultyId", request.FacultyId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.InputBigInt("@LeaveTypeId", request.LeaveTypeId),
                InputDecimal("@AllocatedDays", request.AllocatedDays, 5, 1),
                InputDecimal("@CarriedForwardDays", request.CarriedForwardDays, 5, 1)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<long>("fac.usp_FAC_LeaveBalance_Upsert", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public Task<int> InitializeLeaveBalancesForFacultyAsync(
            long facultyId,
            long? academicYearId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@FacultyId", facultyId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId)
            };

            return _sqlHelper.ExecuteScalarAsync<int>("fac.usp_FAC_LeaveBalance_InitializeForFaculty", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<FacultyLeaveRequestDto>> ListLeaveRequestsAsync(
            long? facultyId = null,
            long? departmentId = null,
            long? academicYearId = null,
            string? status = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@FacultyId", facultyId),
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputString("@Status", NormalizeFilter(status), 24),
                InputDate("@FromDate", fromDate),
                InputDate("@ToDate", toDate)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "fac.usp_FAC_LeaveRequest_List",
                MapLeaveRequest,
                parameters,
                cancellationToken);
        }

        public Task<FacultyLeaveRequestDto?> GetLeaveRequestByIdAsync(
            long leaveRequestId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@LeaveRequestId", leaveRequestId)
            };

            return _sqlHelper.ExecuteSingleAsync(
                "fac.usp_FAC_LeaveRequest_GetById",
                MapLeaveRequest,
                parameters,
                cancellationToken);
        }

        public async Task<long> ApplyLeaveRequestAsync(
            ApplyFacultyLeaveRequest request,
            decimal totalDays,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@FacultyId", request.FacultyId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.InputBigInt("@LeaveTypeId", request.LeaveTypeId),
                SqlParameterHelper.Input("@FromDate", SqlDbType.Date, request.FromDate.Date),
                SqlParameterHelper.Input("@ToDate", SqlDbType.Date, request.ToDate.Date),
                InputDecimal("@TotalDays", totalDays, 5, 1),
                SqlParameterHelper.InputBool("@IsHalfDay", request.IsHalfDay),
                SqlParameterHelper.InputString("@Reason", request.Reason, 500),
                SqlParameterHelper.InputBigInt("@SubstituteFacultyId", request.SubstituteFacultyId)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<long>("fac.usp_FAC_LeaveRequest_Apply", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public async Task<int> ReviewLeaveRequestAsync(
            long leaveRequestId,
            string newStatus,
            long? reviewedByUserId,
            string? reviewedByRole,
            string? reviewerRemarks,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@LeaveRequestId", leaveRequestId),
                SqlParameterHelper.InputString("@NewStatus", newStatus, 24),
                SqlParameterHelper.InputBigInt("@ReviewedByUserId", reviewedByUserId),
                SqlParameterHelper.InputString("@ReviewedByRole", reviewedByRole, 32),
                SqlParameterHelper.InputString("@ReviewerRemarks", reviewerRemarks, 500)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<int>("fac.usp_FAC_LeaveRequest_Review", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public Task<IReadOnlyList<FacultyWorkloadItemDto>> GetWorkloadReportAsync(
            long? academicYearId = null,
            long? departmentId = null,
            int? semesterNumber = null,
            long? facultyId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputInt("@SemesterNumber", semesterNumber),
                SqlParameterHelper.InputBigInt("@FacultyId", facultyId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "fac.usp_FAC_Workload_Report",
                static reader => new FacultyWorkloadItemDto
                {
                    FacultyId = reader.GetInt64(reader.GetOrdinal("FacultyId")),
                    EmployeeCode = reader.GetString(reader.GetOrdinal("EmployeeCode")),
                    FacultyName = reader.GetString(reader.GetOrdinal("FacultyName")),
                    Designation = reader.GetString(reader.GetOrdinal("Designation")),
                    DepartmentId = reader.GetInt64(reader.GetOrdinal("DepartmentId")),
                    DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                    DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                    AcademicYearId = reader.GetInt64(reader.GetOrdinal("AcademicYearId")),
                    YearCode = reader.GetString(reader.GetOrdinal("YearCode")),
                    MaxWeeklyHours = reader.GetInt32(reader.GetOrdinal("MaxWeeklyHours")),
                    AllocatedCoursesCount = reader.GetInt32(reader.GetOrdinal("AllocatedCoursesCount")),
                    AllocatedSectionsCount = reader.GetInt32(reader.GetOrdinal("AllocatedSectionsCount")),
                    TheoryHoursPerWeek = reader.GetDecimal(reader.GetOrdinal("TheoryHoursPerWeek")),
                    LabHoursPerWeek = reader.GetDecimal(reader.GetOrdinal("LabHoursPerWeek")),
                    TotalWeeklyHours = reader.GetDecimal(reader.GetOrdinal("TotalWeeklyHours")),
                    UtilizationPercent = reader.GetDecimal(reader.GetOrdinal("UtilizationPercent")),
                    WorkloadStatus = reader.GetString(reader.GetOrdinal("WorkloadStatus"))
                },
                parameters,
                cancellationToken);
        }

        public Task<IReadOnlyList<FacultyPayrollMonthlyDto>> GetMonthlyPayrollSummaryAsync(
            int year,
            int month,
            long? departmentId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputInt("@Year", year),
                SqlParameterHelper.InputInt("@Month", month),
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "fac.usp_FAC_PayrollSummary_Monthly",
                static reader => new FacultyPayrollMonthlyDto
                {
                    FacultyId = reader.GetInt64(reader.GetOrdinal("FacultyId")),
                    EmployeeCode = reader.GetString(reader.GetOrdinal("EmployeeCode")),
                    FacultyName = reader.GetString(reader.GetOrdinal("FacultyName")),
                    DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                    Designation = reader.GetString(reader.GetOrdinal("Designation")),
                    EmploymentType = reader.GetString(reader.GetOrdinal("EmploymentType")),
                    MonthStart = reader.GetDateTime(reader.GetOrdinal("MonthStart")),
                    MonthEnd = reader.GetDateTime(reader.GetOrdinal("MonthEnd")),
                    TotalCalendarDays = reader.GetInt32(reader.GetOrdinal("TotalCalendarDays")),
                    HolidayDays = reader.GetInt32(reader.GetOrdinal("HolidayDays")),
                    WorkingDays = reader.GetInt32(reader.GetOrdinal("WorkingDays")),
                    PaidLeaveDays = reader.GetDecimal(reader.GetOrdinal("PaidLeaveDays")),
                    UnpaidLeaveDays = reader.GetDecimal(reader.GetOrdinal("UnpaidLeaveDays")),
                    PendingLeaveDays = reader.GetDecimal(reader.GetOrdinal("PendingLeaveDays")),
                    PayableDays = reader.GetDecimal(reader.GetOrdinal("PayableDays"))
                },
                parameters,
                cancellationToken);
        }

        public async Task<long> SubmitFeedbackAsync(
            SubmitFacultyFeedbackRequest request,
            string submissionHash,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@FacultyId", request.FacultyId),
                SqlParameterHelper.InputBigInt("@CourseId", request.CourseId),
                SqlParameterHelper.InputBigInt("@SectionId", request.SectionId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.InputInt("@SemesterNumber", request.SemesterNumber),
                SqlParameterHelper.InputString("@SubmissionHash", submissionHash, 64),
                SqlParameterHelper.Input("@TeachingClarityRating", SqlDbType.TinyInt, checked((byte)request.TeachingClarityRating)),
                SqlParameterHelper.Input("@PunctualityRating", SqlDbType.TinyInt, checked((byte)request.PunctualityRating)),
                SqlParameterHelper.Input("@SubjectKnowledgeRating", SqlDbType.TinyInt, checked((byte)request.SubjectKnowledgeRating)),
                SqlParameterHelper.Input("@InteractionRating", SqlDbType.TinyInt, checked((byte)request.InteractionRating)),
                SqlParameterHelper.InputString("@Comments", request.Comments, 1000)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<long>("fac.usp_FAC_Feedback_Submit", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public Task<IReadOnlyList<FacultyFeedbackSummaryDto>> GetFeedbackSummaryAsync(
            long? facultyId = null,
            long? departmentId = null,
            long? academicYearId = null,
            long? courseId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@FacultyId", facultyId),
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputBigInt("@CourseId", courseId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "fac.usp_FAC_Feedback_GetSummary",
                static reader => new FacultyFeedbackSummaryDto
                {
                    FacultyId = reader.GetInt64(reader.GetOrdinal("FacultyId")),
                    EmployeeCode = reader.GetString(reader.GetOrdinal("EmployeeCode")),
                    FacultyName = reader.GetString(reader.GetOrdinal("FacultyName")),
                    DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                    CourseId = reader.GetInt64(reader.GetOrdinal("CourseId")),
                    CourseCode = reader.GetString(reader.GetOrdinal("CourseCode")),
                    CourseTitle = reader.GetString(reader.GetOrdinal("CourseTitle")),
                    AcademicYearId = reader.GetInt64(reader.GetOrdinal("AcademicYearId")),
                    YearCode = reader.GetString(reader.GetOrdinal("YearCode")),
                    SemesterNumber = reader.GetInt32(reader.GetOrdinal("SemesterNumber")),
                    ResponseCount = reader.GetInt32(reader.GetOrdinal("ResponseCount")),
                    AvgTeachingClarity = reader.GetDecimal(reader.GetOrdinal("AvgTeachingClarity")),
                    AvgPunctuality = reader.GetDecimal(reader.GetOrdinal("AvgPunctuality")),
                    AvgSubjectKnowledge = reader.GetDecimal(reader.GetOrdinal("AvgSubjectKnowledge")),
                    AvgInteraction = reader.GetDecimal(reader.GetOrdinal("AvgInteraction")),
                    OverallAverageRating = reader.GetDecimal(reader.GetOrdinal("OverallAverageRating"))
                },
                parameters,
                cancellationToken);
        }

        public Task<IReadOnlyList<FacultyFeedbackCommentDto>> ListFeedbackCommentsAsync(
            long facultyId,
            long? courseId = null,
            long? academicYearId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@FacultyId", facultyId),
                SqlParameterHelper.InputBigInt("@CourseId", courseId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "fac.usp_FAC_Feedback_ListComments",
                static reader => new FacultyFeedbackCommentDto
                {
                    FeedbackId = reader.GetInt64(reader.GetOrdinal("FeedbackId")),
                    FacultyId = reader.GetInt64(reader.GetOrdinal("FacultyId")),
                    CourseId = reader.GetInt64(reader.GetOrdinal("CourseId")),
                    CourseCode = reader.GetString(reader.GetOrdinal("CourseCode")),
                    CourseTitle = reader.GetString(reader.GetOrdinal("CourseTitle")),
                    SemesterNumber = reader.GetInt32(reader.GetOrdinal("SemesterNumber")),
                    OverallRating = reader.GetDecimal(reader.GetOrdinal("OverallRating")),
                    Comments = reader.GetString(reader.GetOrdinal("Comments")),
                    SubmittedAtUtc = reader.GetDateTime(reader.GetOrdinal("SubmittedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        private static FacultyProfileDto MapProfile(SqlDataReader reader)
        {
            return new FacultyProfileDto
            {
                FacultyId = reader.GetInt64(reader.GetOrdinal("FacultyId")),
                UserId = GetNullableInt64(reader, "UserId"),
                DepartmentId = reader.GetInt64(reader.GetOrdinal("DepartmentId")),
                DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                DepartmentName = reader.GetString(reader.GetOrdinal("DepartmentName")),
                EmployeeCode = reader.GetString(reader.GetOrdinal("EmployeeCode")),
                FirstName = reader.GetString(reader.GetOrdinal("FirstName")),
                LastName = GetNullableString(reader, "LastName"),
                FullName = reader.GetString(reader.GetOrdinal("FullName")),
                Email = reader.GetString(reader.GetOrdinal("Email")),
                Phone = GetNullableString(reader, "Phone"),
                Gender = GetNullableString(reader, "Gender"),
                DateOfBirth = GetNullableDateTime(reader, "DateOfBirth"),
                DateOfJoining = reader.GetDateTime(reader.GetOrdinal("DateOfJoining")),
                Designation = reader.GetString(reader.GetOrdinal("Designation")),
                EmploymentType = reader.GetString(reader.GetOrdinal("EmploymentType")),
                Qualification = reader.GetString(reader.GetOrdinal("Qualification")),
                Specialization = GetNullableString(reader, "Specialization"),
                ExperienceYears = reader.GetDecimal(reader.GetOrdinal("ExperienceYears")),
                MaxWeeklyHours = reader.GetInt32(reader.GetOrdinal("MaxWeeklyHours")),
                IsHod = reader.GetBoolean(reader.GetOrdinal("IsHod")),
                EmploymentStatus = reader.GetString(reader.GetOrdinal("EmploymentStatus")),
                OfficeRoom = GetNullableString(reader, "OfficeRoom"),
                CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
            };
        }

        private static FacultyLeaveRequestDto MapLeaveRequest(SqlDataReader reader)
        {
            return new FacultyLeaveRequestDto
            {
                LeaveRequestId = reader.GetInt64(reader.GetOrdinal("LeaveRequestId")),
                FacultyId = reader.GetInt64(reader.GetOrdinal("FacultyId")),
                EmployeeCode = reader.GetString(reader.GetOrdinal("EmployeeCode")),
                FacultyName = reader.GetString(reader.GetOrdinal("FacultyName")),
                FacultyEmail = HasColumn(reader, "FacultyEmail") ? GetNullableString(reader, "FacultyEmail") : null,
                Designation = reader.GetString(reader.GetOrdinal("Designation")),
                DepartmentId = reader.GetInt64(reader.GetOrdinal("DepartmentId")),
                DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                AcademicYearId = reader.GetInt64(reader.GetOrdinal("AcademicYearId")),
                YearCode = reader.GetString(reader.GetOrdinal("YearCode")),
                LeaveTypeId = reader.GetInt64(reader.GetOrdinal("LeaveTypeId")),
                LeaveCode = reader.GetString(reader.GetOrdinal("LeaveCode")),
                LeaveName = reader.GetString(reader.GetOrdinal("LeaveName")),
                IsPaid = reader.GetBoolean(reader.GetOrdinal("IsPaid")),
                FromDate = reader.GetDateTime(reader.GetOrdinal("FromDate")),
                ToDate = reader.GetDateTime(reader.GetOrdinal("ToDate")),
                TotalDays = reader.GetDecimal(reader.GetOrdinal("TotalDays")),
                IsHalfDay = reader.GetBoolean(reader.GetOrdinal("IsHalfDay")),
                Reason = reader.GetString(reader.GetOrdinal("Reason")),
                SubstituteFacultyId = GetNullableInt64(reader, "SubstituteFacultyId"),
                SubstituteFacultyName = GetNullableString(reader, "SubstituteFacultyName"),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                AppliedAtUtc = reader.GetDateTime(reader.GetOrdinal("AppliedAtUtc")),
                ReviewedByUserId = GetNullableInt64(reader, "ReviewedByUserId"),
                ReviewedByRole = GetNullableString(reader, "ReviewedByRole"),
                ReviewerRemarks = GetNullableString(reader, "ReviewerRemarks"),
                ReviewedAtUtc = GetNullableDateTime(reader, "ReviewedAtUtc"),
                UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
            };
        }

        private static Exception TranslateSqlException(SqlException ex)
        {
            return ex.Number switch
            {
                50029 => new KeyNotFoundException(ex.Message, ex),
                50001 or 50011 or 50012 or 50013 or 50020 or 50021 or 50022 or 50027 or 50031 => new ArgumentException(ex.Message, ex),
                >= 50000 and <= 50099 => new InvalidOperationException(ex.Message, ex),
                2601 or 2627 => new InvalidOperationException("A duplicate record already exists with the same unique key.", ex),
                _ => ex
            };
        }

        private static SqlParameter InputDecimal(string name, decimal value, byte precision, byte scale)
        {
            return new SqlParameter(name, SqlDbType.Decimal)
            {
                Direction = ParameterDirection.Input,
                Precision = precision,
                Scale = scale,
                Value = value
            };
        }

        private static SqlParameter InputDate(string name, DateTime? value)
        {
            return new SqlParameter(name, SqlDbType.Date)
            {
                Direction = ParameterDirection.Input,
                Value = value.HasValue ? value.Value.Date : DBNull.Value
            };
        }

        private static string? NormalizeFilter(string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }

        private static bool HasColumn(SqlDataReader reader, string columnName)
        {
            for (var i = 0; i < reader.FieldCount; i++)
            {
                if (string.Equals(reader.GetName(i), columnName, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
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

        private static DateTime? GetNullableDateTime(SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
        }
    }
}
