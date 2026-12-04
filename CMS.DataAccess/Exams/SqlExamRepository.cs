// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET stored procedure repository for Module 08 Exams and Results (exam schema).

using System.Data;
using CMS.DataAccess.Core;
using CMS.Models.Exams;

namespace CMS.DataAccess.Exams
{
    public sealed class SqlExamRepository : IExamRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlExamRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<IReadOnlyList<ExamTypeDto>> ListTypesAsync(CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[exam].[usp_EXM_Type_List]",
                r => new ExamTypeDto
                {
                    ExamTypeId = r.GetInt64(r.GetOrdinal("ExamTypeId")),
                    TypeCode = r.GetString(r.GetOrdinal("TypeCode")),
                    TypeName = r.GetString(r.GetOrdinal("TypeName")),
                    WeightagePercent = r.GetDecimal(r.GetOrdinal("WeightagePercent")),
                    MaxMarks = r.GetDecimal(r.GetOrdinal("MaxMarks")),
                    PassingPercent = r.GetDecimal(r.GetOrdinal("PassingPercent")),
                    IsActive = r.GetBoolean(r.GetOrdinal("IsActive"))
                },
                null,
                cancellationToken);
        }

        public async Task<long> UpsertTypeAsync(UpsertExamTypeRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[exam].[usp_EXM_Type_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ExamTypeId", request.ExamTypeId),
                    SqlParameterHelper.InputString("@TypeCode", request.TypeCode, 24),
                    SqlParameterHelper.InputString("@TypeName", request.TypeName, 100),
                    SqlParameterHelper.Input("@WeightagePercent", SqlDbType.Decimal, request.WeightagePercent),
                    SqlParameterHelper.Input("@MaxMarks", SqlDbType.Decimal, request.MaxMarks),
                    SqlParameterHelper.Input("@PassingPercent", SqlDbType.Decimal, request.PassingPercent)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<ExamCycleDto>> ListCyclesAsync(long? academicYearId = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[exam].[usp_EXM_Cycle_And_Type_List]",
                r => new ExamCycleDto
                {
                    ExamCycleId = r.GetInt64(r.GetOrdinal("ExamCycleId")),
                    CycleCode = r.GetString(r.GetOrdinal("CycleCode")),
                    CycleName = r.GetString(r.GetOrdinal("CycleName")),
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    YearCode = r.GetString(r.GetOrdinal("YearCode")),
                    SemesterNumber = r.GetInt32(r.GetOrdinal("SemesterNumber")),
                    RegulationId = r.GetInt64(r.GetOrdinal("RegulationId")),
                    RegulationCode = r.GetString(r.GetOrdinal("RegulationCode")),
                    StartDate = r.GetDateTime(r.GetOrdinal("StartDate")),
                    EndDate = r.GetDateTime(r.GetOrdinal("EndDate")),
                    ResultsPublished = r.GetBoolean(r.GetOrdinal("ResultsPublished")),
                    PublishedAtUtc = r.IsDBNull(r.GetOrdinal("PublishedAtUtc")) ? null : r.GetDateTime(r.GetOrdinal("PublishedAtUtc")),
                    IsActive = r.GetBoolean(r.GetOrdinal("IsActive"))
                },
                new[] { SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId) },
                cancellationToken);
        }

        public async Task<long> UpsertCycleAsync(UpsertExamCycleRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[exam].[usp_EXM_Cycle_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ExamCycleId", request.ExamCycleId),
                    SqlParameterHelper.InputString("@CycleCode", request.CycleCode, 32),
                    SqlParameterHelper.InputString("@CycleName", request.CycleName, 150),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                    SqlParameterHelper.InputInt("@SemesterNumber", request.SemesterNumber),
                    SqlParameterHelper.InputBigInt("@RegulationId", request.RegulationId),
                    SqlParameterHelper.Input("@StartDate", SqlDbType.Date, request.StartDate.Date),
                    SqlParameterHelper.Input("@EndDate", SqlDbType.Date, request.EndDate.Date)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<ExamDateSheetItemDto>> ListDateSheetAsync(long? examCycleId = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[exam].[usp_EXM_DateSheet_List]",
                r => new ExamDateSheetItemDto
                {
                    DateSheetId = r.GetInt64(r.GetOrdinal("DateSheetId")),
                    ExamCycleId = r.GetInt64(r.GetOrdinal("ExamCycleId")),
                    CycleCode = r.GetString(r.GetOrdinal("CycleCode")),
                    ExamTypeId = r.GetInt64(r.GetOrdinal("ExamTypeId")),
                    TypeCode = r.GetString(r.GetOrdinal("TypeCode")),
                    TypeName = r.GetString(r.GetOrdinal("TypeName")),
                    CourseId = r.GetInt64(r.GetOrdinal("CourseId")),
                    CourseCode = r.GetString(r.GetOrdinal("CourseCode")),
                    CourseTitle = r.GetString(r.GetOrdinal("CourseTitle")),
                    Credits = r.GetDecimal(r.GetOrdinal("Credits")),
                    ExamDate = r.GetDateTime(r.GetOrdinal("ExamDate")),
                    SessionSlot = r.GetString(r.GetOrdinal("SessionSlot")),
                    RoomId = r.GetInt64(r.GetOrdinal("RoomId")),
                    RoomCode = r.GetString(r.GetOrdinal("RoomCode")),
                    InvigilatorFacultyId = r.GetInt64(r.GetOrdinal("InvigilatorFacultyId")),
                    InvigilatorName = r.GetString(r.GetOrdinal("InvigilatorName"))
                },
                new[] { SqlParameterHelper.InputBigInt("@ExamCycleId", examCycleId) },
                cancellationToken);
        }

        public async Task<UpsertDateSheetResultDto> UpsertDateSheetAsync(UpsertExamDateSheetRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteSingleAsync(
                "[exam].[usp_EXM_DateSheet_Upsert]",
                r => new UpsertDateSheetResultDto
                {
                    ResultCode = r.GetInt32(r.GetOrdinal("ResultCode")),
                    ResultMessage = r.GetString(r.GetOrdinal("ResultMessage")),
                    DateSheetId = r.IsDBNull(r.GetOrdinal("DateSheetId")) ? null : r.GetInt64(r.GetOrdinal("DateSheetId"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@DateSheetId", request.DateSheetId),
                    SqlParameterHelper.InputBigInt("@ExamCycleId", request.ExamCycleId),
                    SqlParameterHelper.InputBigInt("@ExamTypeId", request.ExamTypeId),
                    SqlParameterHelper.InputBigInt("@CourseId", request.CourseId),
                    SqlParameterHelper.Input("@ExamDate", SqlDbType.Date, request.ExamDate.Date),
                    SqlParameterHelper.InputString("@SessionSlot", request.SessionSlot, 8),
                    SqlParameterHelper.InputBigInt("@RoomId", request.RoomId),
                    SqlParameterHelper.InputBigInt("@InvigilatorFacultyId", request.InvigilatorFacultyId)
                },
                cancellationToken).ConfigureAwait(false) ?? new UpsertDateSheetResultDto { ResultCode = -1 };
        }

        public Task<IReadOnlyList<HallTicketDto>> ListHallTicketsAsync(long? examCycleId = null, long? studentId = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[exam].[usp_EXM_HallTicket_List]",
                r => new HallTicketDto
                {
                    HallTicketId = r.GetInt64(r.GetOrdinal("HallTicketId")),
                    ExamCycleId = r.GetInt64(r.GetOrdinal("ExamCycleId")),
                    CycleCode = r.GetString(r.GetOrdinal("CycleCode")),
                    CycleName = r.GetString(r.GetOrdinal("CycleName")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    HallTicketNo = r.GetString(r.GetOrdinal("HallTicketNo")),
                    AttendancePercent = r.GetDecimal(r.GetOrdinal("AttendancePercent")),
                    AttendanceStatus = r.GetString(r.GetOrdinal("AttendanceStatus")),
                    IsFeeCleared = r.GetBoolean(r.GetOrdinal("IsFeeCleared")),
                    IsPrincipalOverride = r.GetBoolean(r.GetOrdinal("IsPrincipalOverride")),
                    OverrideReason = r.IsDBNull(r.GetOrdinal("OverrideReason")) ? null : r.GetString(r.GetOrdinal("OverrideReason")),
                    EligibilityStatus = r.GetString(r.GetOrdinal("EligibilityStatus")),
                    IssuedAtUtc = r.GetDateTime(r.GetOrdinal("IssuedAtUtc"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ExamCycleId", examCycleId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId)
                },
                cancellationToken);
        }

        public async Task<(long HallTicketId, string HallTicketNo)> SaveHallTicketAsync(long examCycleId, long studentId, string enrolmentNo, string studentName, decimal attendancePercent, string attendanceStatus, bool isFeeCleared, bool isOverride, string? overrideReason, string eligibilityStatus, CancellationToken cancellationToken = default)
        {
            var res = await _sqlHelper.ExecuteSingleAsync(
                "[exam].[usp_EXM_HallTicket_Upsert]",
                r => (r.GetInt64(r.GetOrdinal("HallTicketId")), r.GetString(r.GetOrdinal("HallTicketNo"))),
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ExamCycleId", examCycleId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@EnrolmentNo", enrolmentNo, 32),
                    SqlParameterHelper.InputString("@StudentName", studentName, 150),
                    SqlParameterHelper.Input("@AttendancePercent", SqlDbType.Decimal, attendancePercent),
                    SqlParameterHelper.InputString("@AttendanceStatus", attendanceStatus, 32),
                    SqlParameterHelper.InputBool("@IsFeeCleared", isFeeCleared),
                    SqlParameterHelper.InputBool("@IsPrincipalOverride", isOverride),
                    SqlParameterHelper.InputString("@OverrideReason", overrideReason, 250),
                    SqlParameterHelper.InputString("@EligibilityStatus", eligibilityStatus, 32)
                },
                cancellationToken).ConfigureAwait(false);
            return res;
        }

        public Task<IReadOnlyList<ExamMarkDto>> ListMarksAsync(long? examCycleId = null, long? examTypeId = null, long? courseId = null, long? studentId = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[exam].[usp_EXM_Marks_List]",
                r => new ExamMarkDto
                {
                    MarkId = r.GetInt64(r.GetOrdinal("MarkId")),
                    ExamCycleId = r.GetInt64(r.GetOrdinal("ExamCycleId")),
                    ExamTypeId = r.GetInt64(r.GetOrdinal("ExamTypeId")),
                    TypeCode = r.GetString(r.GetOrdinal("TypeCode")),
                    WeightagePercent = r.GetDecimal(r.GetOrdinal("WeightagePercent")),
                    CourseId = r.GetInt64(r.GetOrdinal("CourseId")),
                    CourseCode = r.GetString(r.GetOrdinal("CourseCode")),
                    CourseTitle = r.GetString(r.GetOrdinal("CourseTitle")),
                    Credits = r.GetDecimal(r.GetOrdinal("Credits")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    MaxMarks = r.GetDecimal(r.GetOrdinal("MaxMarks")),
                    MarksObtained = r.GetDecimal(r.GetOrdinal("MarksObtained")),
                    IsAbsent = r.GetBoolean(r.GetOrdinal("IsAbsent")),
                    IsUfmHold = r.GetBoolean(r.GetOrdinal("IsUfmHold")),
                    IsLocked = r.GetBoolean(r.GetOrdinal("IsLocked")),
                    SubmittedByFacultyId = r.IsDBNull(r.GetOrdinal("SubmittedByFacultyId")) ? null : r.GetInt64(r.GetOrdinal("SubmittedByFacultyId")),
                    UpdatedAtUtc = r.GetDateTime(r.GetOrdinal("UpdatedAtUtc"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ExamCycleId", examCycleId),
                    SqlParameterHelper.InputBigInt("@ExamTypeId", examTypeId),
                    SqlParameterHelper.InputBigInt("@CourseId", courseId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId)
                },
                cancellationToken);
        }

        public async Task<(int ResultCode, string ResultMessage, long? MarkId)> UpsertMarkAsync(SaveExamMarkRequest request, long? facultyId, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteSingleAsync(
                "[exam].[usp_EXM_Marks_Upsert]",
                r => (r.GetInt32(r.GetOrdinal("ResultCode")), r.GetString(r.GetOrdinal("ResultMessage")), r.IsDBNull(r.GetOrdinal("MarkId")) ? (long?)null : r.GetInt64(r.GetOrdinal("MarkId"))),
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ExamCycleId", request.ExamCycleId),
                    SqlParameterHelper.InputBigInt("@ExamTypeId", request.ExamTypeId),
                    SqlParameterHelper.InputBigInt("@CourseId", request.CourseId),
                    SqlParameterHelper.InputBigInt("@StudentId", request.StudentId),
                    SqlParameterHelper.InputString("@EnrolmentNo", request.EnrolmentNo, 32),
                    SqlParameterHelper.InputString("@StudentName", request.StudentName, 150),
                    SqlParameterHelper.Input("@MarksObtained", SqlDbType.Decimal, request.MarksObtained),
                    SqlParameterHelper.InputBool("@IsAbsent", request.IsAbsent),
                    SqlParameterHelper.InputBool("@IsUfmHold", request.IsUfmHold),
                    SqlParameterHelper.InputBigInt("@SubmittedByFacultyId", facultyId)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<int> LockMarksAsync(LockExamMarksRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[exam].[usp_EXM_Marks_Lock]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ExamCycleId", request.ExamCycleId),
                    SqlParameterHelper.InputBigInt("@ExamTypeId", request.ExamTypeId),
                    SqlParameterHelper.InputBigInt("@CourseId", request.CourseId)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<int> ModerateMarkAsync(long markId, decimal revisedMarks, string moderationType, string reason, long approvedByUserId, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[exam].[usp_EXM_Marks_Moderate]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@MarkId", markId),
                    SqlParameterHelper.Input("@RevisedMarks", SqlDbType.Decimal, revisedMarks),
                    SqlParameterHelper.InputString("@ModerationType", moderationType, 24),
                    SqlParameterHelper.InputString("@Reason", reason, 300),
                    SqlParameterHelper.InputBigInt("@ApprovedByUserId", approvedByUserId)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task SaveCourseAndSemesterResultAsync(StudentSemesterResultDto semResult, StudentCourseResultDto courseResult, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(semResult);
            ArgumentNullException.ThrowIfNull(courseResult);
            await _sqlHelper.ExecuteScalarAsync<int>(
                "[exam].[usp_EXM_Result_Save]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ExamCycleId", semResult.ExamCycleId),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", semResult.AcademicYearId),
                    SqlParameterHelper.InputInt("@SemesterNumber", semResult.SemesterNumber),
                    SqlParameterHelper.InputBigInt("@StudentId", semResult.StudentId),
                    SqlParameterHelper.InputString("@EnrolmentNo", semResult.EnrolmentNo, 32),
                    SqlParameterHelper.InputString("@StudentName", semResult.StudentName, 150),
                    SqlParameterHelper.Input("@TotalCreditsRegistered", SqlDbType.Decimal, semResult.TotalCreditsRegistered),
                    SqlParameterHelper.Input("@TotalCreditsEarned", SqlDbType.Decimal, semResult.TotalCreditsEarned),
                    SqlParameterHelper.Input("@Sgpa", SqlDbType.Decimal, semResult.Sgpa),
                    SqlParameterHelper.Input("@Cgpa", SqlDbType.Decimal, semResult.Cgpa),
                    SqlParameterHelper.InputInt("@BacklogCount", semResult.BacklogCount),
                    SqlParameterHelper.InputString("@ResultStatus", semResult.ResultStatus, 24),
                    SqlParameterHelper.InputBigInt("@CourseId", courseResult.CourseId),
                    SqlParameterHelper.InputString("@CourseCode", courseResult.CourseCode, 24),
                    SqlParameterHelper.InputString("@CourseTitle", courseResult.CourseTitle, 150),
                    SqlParameterHelper.Input("@Credits", SqlDbType.Decimal, courseResult.Credits),
                    SqlParameterHelper.Input("@TotalWeightedMarks", SqlDbType.Decimal, courseResult.TotalWeightedMarks),
                    SqlParameterHelper.InputString("@GradeLetter", courseResult.GradeLetter, 8),
                    SqlParameterHelper.Input("@GradePoint", SqlDbType.Decimal, courseResult.GradePoint),
                    SqlParameterHelper.InputBool("@IsPass", courseResult.IsPass),
                    SqlParameterHelper.InputBool("@IsBacklog", courseResult.IsBacklog),
                    SqlParameterHelper.InputBool("@IsUfmHold", courseResult.IsUfmHold)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<StudentSemesterResultDto>> ListSemesterResultsAsync(long? examCycleId = null, long? studentId = null, bool publishedOnly = false, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[exam].[usp_EXM_Result_List]",
                r => new StudentSemesterResultDto
                {
                    SemesterResultId = r.GetInt64(r.GetOrdinal("SemesterResultId")),
                    ExamCycleId = r.GetInt64(r.GetOrdinal("ExamCycleId")),
                    CycleCode = r.GetString(r.GetOrdinal("CycleCode")),
                    CycleName = r.GetString(r.GetOrdinal("CycleName")),
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    SemesterNumber = r.GetInt32(r.GetOrdinal("SemesterNumber")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    TotalCreditsRegistered = r.GetDecimal(r.GetOrdinal("TotalCreditsRegistered")),
                    TotalCreditsEarned = r.GetDecimal(r.GetOrdinal("TotalCreditsEarned")),
                    Sgpa = r.GetDecimal(r.GetOrdinal("Sgpa")),
                    Cgpa = r.GetDecimal(r.GetOrdinal("Cgpa")),
                    BacklogCount = r.GetInt32(r.GetOrdinal("BacklogCount")),
                    ResultStatus = r.GetString(r.GetOrdinal("ResultStatus")),
                    IsPublished = r.GetBoolean(r.GetOrdinal("IsPublished")),
                    PublishedAtUtc = r.IsDBNull(r.GetOrdinal("PublishedAtUtc")) ? null : r.GetDateTime(r.GetOrdinal("PublishedAtUtc"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ExamCycleId", examCycleId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputBool("@PublishedOnly", publishedOnly)
                },
                cancellationToken);
        }

        public Task<IReadOnlyList<StudentCourseResultDto>> ListCourseResultsAsync(long examCycleId, long? studentId = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[exam].[usp_EXM_CourseResult_List]",
                r => new StudentCourseResultDto
                {
                    CourseResultId = r.GetInt64(r.GetOrdinal("CourseResultId")),
                    ExamCycleId = r.GetInt64(r.GetOrdinal("ExamCycleId")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    CourseId = r.GetInt64(r.GetOrdinal("CourseId")),
                    CourseCode = r.GetString(r.GetOrdinal("CourseCode")),
                    CourseTitle = r.GetString(r.GetOrdinal("CourseTitle")),
                    Credits = r.GetDecimal(r.GetOrdinal("Credits")),
                    TotalWeightedMarks = r.GetDecimal(r.GetOrdinal("TotalWeightedMarks")),
                    GradeLetter = r.GetString(r.GetOrdinal("GradeLetter")),
                    GradePoint = r.GetDecimal(r.GetOrdinal("GradePoint")),
                    IsPass = r.GetBoolean(r.GetOrdinal("IsPass")),
                    IsBacklog = r.GetBoolean(r.GetOrdinal("IsBacklog")),
                    IsUfmHold = r.GetBoolean(r.GetOrdinal("IsUfmHold"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ExamCycleId", examCycleId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId)
                },
                cancellationToken);
        }

        public async Task<int> PublishCycleResultsAsync(long examCycleId, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[exam].[usp_EXM_Cycle_Publish]",
                new[] { SqlParameterHelper.InputBigInt("@ExamCycleId", examCycleId) },
                cancellationToken).ConfigureAwait(false);
        }
    }
}
