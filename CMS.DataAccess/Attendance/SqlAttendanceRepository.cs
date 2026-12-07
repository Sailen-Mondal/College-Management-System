// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET repository executing att.usp_ATT_* stored procedures via ISqlHelper and TVPs.

using System.Data;
using CMS.DataAccess.Core;
using CMS.Models.Attendance;
using Microsoft.Data.SqlClient;
using Microsoft.Data.SqlClient.Server;

namespace CMS.DataAccess.Attendance
{
    public sealed class SqlAttendanceRepository : IAttendanceRepository
    {
        private static readonly SqlMetaData[] AttendanceRecordTvpSchema =
        {
            new SqlMetaData("StudentId", SqlDbType.BigInt),
            new SqlMetaData("EnrolmentNo", SqlDbType.NVarChar, 32),
            new SqlMetaData("StudentName", SqlDbType.NVarChar, 150),
            new SqlMetaData("Status", SqlDbType.NChar, 1),
            new SqlMetaData("Remarks", SqlDbType.NVarChar, 200)
        };

        private readonly ISqlHelper _sqlHelper;

        public SqlAttendanceRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<IReadOnlyList<StudentRosterItemDto>> ListRosterBySectionAsync(
            long academicYearId,
            long sectionId,
            string? labBatchCode = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputBigInt("@SectionId", sectionId),
                SqlParameterHelper.InputString("@LabBatchCode", Normalize(labBatchCode), 8)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "att.usp_ATT_Roster_ListBySection",
                static r => new StudentRosterItemDto
                {
                    RosterId = r.GetInt64(r.GetOrdinal("RosterId")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    SectionId = r.GetInt64(r.GetOrdinal("SectionId")),
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    LabBatchCode = r.GetString(r.GetOrdinal("LabBatchCode")),
                    StudentEmail = GetNullableString(r, "StudentEmail"),
                    ParentMobile = GetNullableString(r, "ParentMobile")
                },
                parameters,
                cancellationToken);
        }

        public Task<IReadOnlyList<AttendanceSessionSummaryDto>> ListSessionsAsync(
            long? academicYearId = null,
            long? sectionId = null,
            long? courseId = null,
            long? facultyId = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputBigInt("@SectionId", sectionId),
                SqlParameterHelper.InputBigInt("@CourseId", courseId),
                SqlParameterHelper.InputBigInt("@FacultyId", facultyId),
                InputDate("@FromDate", fromDate),
                InputDate("@ToDate", toDate)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "att.usp_ATT_Session_List",
                static r => new AttendanceSessionSummaryDto
                {
                    SessionId = r.GetInt64(r.GetOrdinal("SessionId")),
                    TimetableEntryId = r.GetInt64(r.GetOrdinal("TimetableEntryId")),
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    SemesterNumber = r.GetInt32(r.GetOrdinal("SemesterNumber")),
                    SectionId = r.GetInt64(r.GetOrdinal("SectionId")),
                    SectionCode = r.GetString(r.GetOrdinal("SectionCode")),
                    ProgramCode = r.GetString(r.GetOrdinal("ProgramCode")),
                    CourseId = r.GetInt64(r.GetOrdinal("CourseId")),
                    CourseCode = r.GetString(r.GetOrdinal("CourseCode")),
                    CourseTitle = r.GetString(r.GetOrdinal("CourseTitle")),
                    FacultyId = r.GetInt64(r.GetOrdinal("FacultyId")),
                    FacultyName = r.GetString(r.GetOrdinal("FacultyName")),
                    DepartmentId = r.GetInt64(r.GetOrdinal("DepartmentId")),
                    PeriodSlotId = r.GetInt64(r.GetOrdinal("PeriodSlotId")),
                    SlotCode = r.GetString(r.GetOrdinal("SlotCode")),
                    SlotName = r.GetString(r.GetOrdinal("SlotName")),
                    AttendanceDate = r.GetDateTime(r.GetOrdinal("AttendanceDate")),
                    EditWindowExpiresAtUtc = r.GetDateTime(r.GetOrdinal("EditWindowExpiresAtUtc")),
                    IsLocked = r.GetBoolean(r.GetOrdinal("IsLocked")),
                    OverrideReason = GetNullableString(r, "OverrideReason"),
                    OverrideApprovedByUserId = GetNullableInt64(r, "OverrideApprovedByUserId"),
                    OverrideApprovedAtUtc = GetNullableDateTime(r, "OverrideApprovedAtUtc"),
                    UpdatedAtUtc = r.GetDateTime(r.GetOrdinal("UpdatedAtUtc")),
                    PresentCount = r.GetInt32(r.GetOrdinal("PresentCount")),
                    AbsentCount = r.GetInt32(r.GetOrdinal("AbsentCount")),
                    LeaveCount = r.GetInt32(r.GetOrdinal("LeaveCount")),
                    OdCount = r.GetInt32(r.GetOrdinal("OdCount"))
                },
                parameters,
                cancellationToken);
        }

        public Task<AttendanceSessionSummaryDto?> GetSessionByIdAsync(long sessionId, CancellationToken cancellationToken = default)
        {
            var parameters = new[] { SqlParameterHelper.InputBigInt("@SessionId", sessionId) };

            return _sqlHelper.ExecuteSingleAsync(
                "att.usp_ATT_Session_GetById",
                static r => new AttendanceSessionSummaryDto
                {
                    SessionId = r.GetInt64(r.GetOrdinal("SessionId")),
                    TimetableEntryId = r.GetInt64(r.GetOrdinal("TimetableEntryId")),
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    SemesterNumber = r.GetInt32(r.GetOrdinal("SemesterNumber")),
                    SectionId = r.GetInt64(r.GetOrdinal("SectionId")),
                    SectionCode = r.GetString(r.GetOrdinal("SectionCode")),
                    ProgramCode = r.GetString(r.GetOrdinal("ProgramCode")),
                    CourseId = r.GetInt64(r.GetOrdinal("CourseId")),
                    CourseCode = r.GetString(r.GetOrdinal("CourseCode")),
                    CourseTitle = r.GetString(r.GetOrdinal("CourseTitle")),
                    FacultyId = r.GetInt64(r.GetOrdinal("FacultyId")),
                    FacultyName = r.GetString(r.GetOrdinal("FacultyName")),
                    DepartmentId = r.GetInt64(r.GetOrdinal("DepartmentId")),
                    PeriodSlotId = r.GetInt64(r.GetOrdinal("PeriodSlotId")),
                    SlotCode = r.GetString(r.GetOrdinal("SlotCode")),
                    SlotName = r.GetString(r.GetOrdinal("SlotName")),
                    AttendanceDate = r.GetDateTime(r.GetOrdinal("AttendanceDate")),
                    EditWindowExpiresAtUtc = r.GetDateTime(r.GetOrdinal("EditWindowExpiresAtUtc")),
                    IsLocked = r.GetBoolean(r.GetOrdinal("IsLocked")),
                    OverrideReason = GetNullableString(r, "OverrideReason"),
                    OverrideApprovedByUserId = GetNullableInt64(r, "OverrideApprovedByUserId"),
                    OverrideApprovedAtUtc = GetNullableDateTime(r, "OverrideApprovedAtUtc"),
                    UpdatedAtUtc = r.GetDateTime(r.GetOrdinal("UpdatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        public Task<IReadOnlyList<AttendanceRecordDto>> ListSessionRecordsAsync(long sessionId, CancellationToken cancellationToken = default)
        {
            var parameters = new[] { SqlParameterHelper.InputBigInt("@SessionId", sessionId) };

            return _sqlHelper.ExecuteReaderAsync(
                "att.usp_ATT_Session_ListRecords",
                static r => new AttendanceRecordDto
                {
                    AttendanceRecordId = r.GetInt64(r.GetOrdinal("AttendanceRecordId")),
                    SessionId = r.GetInt64(r.GetOrdinal("SessionId")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    Status = r.GetString(r.GetOrdinal("Status")).Trim(),
                    Remarks = GetNullableString(r, "Remarks"),
                    UpdatedAtUtc = r.GetDateTime(r.GetOrdinal("UpdatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        public Task<long> SaveSessionMarkingsAsync(
            long timetableEntryId,
            DateTime attendanceDate,
            DateTime editWindowExpiresAtUtc,
            long? actorUserId,
            bool isOverride,
            string? overrideReason,
            IReadOnlyList<StudentAttendanceMarkInput> markings,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(markings);

            var tvp = TvpBuilder.BuildParameter(
                "@Records",
                "att.AttendanceRecordTableType",
                AttendanceRecordTvpSchema,
                markings,
                static (record, item) =>
                {
                    record.SetInt64(0, item.StudentId);
                    record.SetString(1, item.EnrolmentNo);
                    record.SetString(2, item.StudentName);
                    record.SetString(3, item.Status);
                    TvpBuilder.SetNullableString(record, 4, item.Remarks);
                });

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@TimetableEntryId", timetableEntryId),
                SqlParameterHelper.Input("@AttendanceDate", SqlDbType.Date, attendanceDate.Date),
                SqlParameterHelper.InputDateTime2("@EditWindowExpiresAtUtc", editWindowExpiresAtUtc),
                SqlParameterHelper.InputBigInt("@ActorUserId", actorUserId),
                SqlParameterHelper.InputBool("@IsOverride", isOverride),
                SqlParameterHelper.InputString("@OverrideReason", Normalize(overrideReason), 300),
                tvp
            };

            return _sqlHelper.ExecuteScalarAsync<long>("att.usp_ATT_Session_SaveMarkings", parameters, cancellationToken);
        }

        public Task<IReadOnlyList<StudentSubjectAttendanceDto>> ListStudentPercentagesAsync(
            long? academicYearId = null,
            long? sectionId = null,
            long? courseId = null,
            long? studentId = null,
            decimal? belowPercent = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputBigInt("@SectionId", sectionId),
                SqlParameterHelper.InputBigInt("@CourseId", courseId),
                SqlParameterHelper.InputBigInt("@StudentId", studentId),
                InputNullableDecimal("@BelowPercent", belowPercent, 5, 2)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "att.usp_ATT_StudentPercentage_List",
                static r => new StudentSubjectAttendanceDto
                {
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    SemesterNumber = r.GetInt32(r.GetOrdinal("SemesterNumber")),
                    SectionId = r.GetInt64(r.GetOrdinal("SectionId")),
                    SectionCode = r.GetString(r.GetOrdinal("SectionCode")),
                    ProgramCode = r.GetString(r.GetOrdinal("ProgramCode")),
                    CourseId = r.GetInt64(r.GetOrdinal("CourseId")),
                    CourseCode = r.GetString(r.GetOrdinal("CourseCode")),
                    CourseTitle = r.GetString(r.GetOrdinal("CourseTitle")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    StudentEmail = GetNullableString(r, "StudentEmail"),
                    ParentMobile = GetNullableString(r, "ParentMobile"),
                    TotalClasses = r.GetInt32(r.GetOrdinal("TotalClasses")),
                    PresentCount = r.GetInt32(r.GetOrdinal("PresentCount")),
                    AbsentCount = r.GetInt32(r.GetOrdinal("AbsentCount")),
                    LeaveCount = r.GetInt32(r.GetOrdinal("LeaveCount")),
                    OdCount = r.GetInt32(r.GetOrdinal("OdCount")),
                    AttendancePercent = r.GetDecimal(r.GetOrdinal("AttendancePercent"))
                },
                parameters,
                cancellationToken);
        }

        public async Task<bool> TryRecordAlertWithCooldownAsync(
            long academicYearId,
            long studentId,
            long courseId,
            decimal currentPercent,
            decimal thresholdPercent,
            string channel,
            string recipient,
            int cooldownHours,
            long? outboxJobId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputBigInt("@StudentId", studentId),
                SqlParameterHelper.InputBigInt("@CourseId", courseId),
                InputDecimal("@CurrentPercent", currentPercent, 5, 2),
                InputDecimal("@ThresholdPercent", thresholdPercent, 5, 2),
                SqlParameterHelper.InputString("@Channel", channel, 16),
                SqlParameterHelper.InputString("@Recipient", recipient, 256),
                SqlParameterHelper.InputInt("@CooldownHours", cooldownHours),
                SqlParameterHelper.InputBigInt("@OutboxJobId", outboxJobId)
            };

            return await _sqlHelper
                .ExecuteScalarAsync<bool>("att.usp_ATT_Alert_TryRecordCooldown", parameters, cancellationToken)
                .ConfigureAwait(false);
        }

        public Task<IReadOnlyList<DailyAbsenteeItemDto>> ListDailyAbsenteesAsync(
            DateTime attendanceDate,
            long? academicYearId = null,
            long? sectionId = null,
            long? courseId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.Input("@AttendanceDate", SqlDbType.Date, attendanceDate.Date),
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputBigInt("@SectionId", sectionId),
                SqlParameterHelper.InputBigInt("@CourseId", courseId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "att.usp_ATT_DailyAbsentees_List",
                static r => new DailyAbsenteeItemDto
                {
                    SessionId = r.GetInt64(r.GetOrdinal("SessionId")),
                    AttendanceDate = r.GetDateTime(r.GetOrdinal("AttendanceDate")),
                    SectionId = r.GetInt64(r.GetOrdinal("SectionId")),
                    SectionCode = r.GetString(r.GetOrdinal("SectionCode")),
                    ProgramCode = r.GetString(r.GetOrdinal("ProgramCode")),
                    CourseId = r.GetInt64(r.GetOrdinal("CourseId")),
                    CourseCode = r.GetString(r.GetOrdinal("CourseCode")),
                    CourseTitle = r.GetString(r.GetOrdinal("CourseTitle")),
                    SlotCode = r.GetString(r.GetOrdinal("SlotCode")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    Status = r.GetString(r.GetOrdinal("Status")).Trim(),
                    Remarks = GetNullableString(r, "Remarks"),
                    ParentMobile = GetNullableString(r, "ParentMobile")
                },
                parameters,
                cancellationToken);
        }

        public Task<IReadOnlyList<MonthlyRegisterEntryDto>> ListMonthlyRegisterAsync(
            long academicYearId,
            int yearNumber,
            int monthNumber,
            long? sectionId = null,
            long? courseId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputInt("@YearNumber", yearNumber),
                SqlParameterHelper.InputInt("@MonthNumber", monthNumber),
                SqlParameterHelper.InputBigInt("@SectionId", sectionId),
                SqlParameterHelper.InputBigInt("@CourseId", courseId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "att.usp_ATT_MonthlyRegister_List",
                static r => new MonthlyRegisterEntryDto
                {
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    SectionId = r.GetInt64(r.GetOrdinal("SectionId")),
                    SectionCode = r.GetString(r.GetOrdinal("SectionCode")),
                    CourseId = r.GetInt64(r.GetOrdinal("CourseId")),
                    CourseCode = r.GetString(r.GetOrdinal("CourseCode")),
                    CourseTitle = r.GetString(r.GetOrdinal("CourseTitle")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    TotalClasses = r.GetInt32(r.GetOrdinal("TotalClasses")),
                    PresentCount = r.GetInt32(r.GetOrdinal("PresentCount")),
                    AbsentCount = r.GetInt32(r.GetOrdinal("AbsentCount")),
                    LeaveCount = r.GetInt32(r.GetOrdinal("LeaveCount")),
                    OdCount = r.GetInt32(r.GetOrdinal("OdCount")),
                    AttendancePercent = r.GetDecimal(r.GetOrdinal("AttendancePercent"))
                },
                parameters,
                cancellationToken);
        }

        public Task<IReadOnlyList<ExamAttendanceEligibilityDto>> GetExamEligibilitySummaryAsync(
            long academicYearId,
            int? semesterNumber = null,
            long? sectionId = null,
            long? studentId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputInt("@SemesterNumber", semesterNumber),
                SqlParameterHelper.InputBigInt("@SectionId", sectionId),
                SqlParameterHelper.InputBigInt("@StudentId", studentId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "att.usp_ATT_ExamEligibility_GetSummary",
                static r => new ExamAttendanceEligibilityDto
                {
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    SemesterNumber = r.GetInt32(r.GetOrdinal("SemesterNumber")),
                    SectionId = r.GetInt64(r.GetOrdinal("SectionId")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    TotalClasses = r.GetInt32(r.GetOrdinal("TotalClasses")),
                    AttendedClasses = r.GetInt32(r.GetOrdinal("AttendedClasses")),
                    OverallPercent = r.GetDecimal(r.GetOrdinal("OverallPercent")),
                    HasApprovedCondonation = r.GetBoolean(r.GetOrdinal("HasApprovedCondonation")),
                    EligibilityStatus = r.GetString(r.GetOrdinal("EligibilityStatus"))
                },
                parameters,
                cancellationToken);
        }

        public Task<IReadOnlyList<CondonationRequestDto>> ListCondonationsAsync(
            long? academicYearId = null,
            string? status = null,
            long? studentId = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputString("@Status", Normalize(status), 24),
                SqlParameterHelper.InputBigInt("@StudentId", studentId)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "att.usp_ATT_Condonation_List",
                static r => new CondonationRequestDto
                {
                    CondonationRequestId = r.GetInt64(r.GetOrdinal("CondonationRequestId")),
                    AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
                    SemesterNumber = r.GetInt32(r.GetOrdinal("SemesterNumber")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    CourseId = GetNullableInt64(r, "CourseId"),
                    CourseCode = GetNullableString(r, "CourseCode"),
                    CurrentPercent = r.GetDecimal(r.GetOrdinal("CurrentPercent")),
                    Reason = r.GetString(r.GetOrdinal("Reason")),
                    Status = r.GetString(r.GetOrdinal("Status")),
                    ReviewedByUserId = GetNullableInt64(r, "ReviewedByUserId"),
                    ReviewerRemarks = GetNullableString(r, "ReviewerRemarks"),
                    CreatedAtUtc = r.GetDateTime(r.GetOrdinal("CreatedAtUtc")),
                    ReviewedAtUtc = GetNullableDateTime(r, "ReviewedAtUtc")
                },
                parameters,
                cancellationToken);
        }

        public Task<long> CreateCondonationAsync(CreateCondonationRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.InputInt("@SemesterNumber", request.SemesterNumber),
                SqlParameterHelper.InputBigInt("@StudentId", request.StudentId),
                SqlParameterHelper.InputString("@EnrolmentNo", request.EnrolmentNo, 32),
                SqlParameterHelper.InputString("@StudentName", request.StudentName, 150),
                SqlParameterHelper.InputBigInt("@CourseId", request.CourseId),
                InputDecimal("@CurrentPercent", request.CurrentPercent, 5, 2),
                SqlParameterHelper.InputString("@Reason", request.Reason, 400)
            };

            return _sqlHelper.ExecuteScalarAsync<long>("att.usp_ATT_Condonation_Create", parameters, cancellationToken);
        }

        public Task<int> ReviewCondonationAsync(
            long condonationRequestId,
            string status,
            long reviewedByUserId,
            string? reviewerRemarks,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@CondonationRequestId", condonationRequestId),
                SqlParameterHelper.InputString("@Status", status, 24),
                SqlParameterHelper.InputBigInt("@ReviewedByUserId", reviewedByUserId),
                SqlParameterHelper.InputString("@ReviewerRemarks", Normalize(reviewerRemarks), 300)
            };

            return _sqlHelper.ExecuteScalarAsync<int>("att.usp_ATT_Condonation_Review", parameters, cancellationToken);
        }

        public async Task<bool> InsertBiometricPunchWithDebounceAsync(
            BiometricPunchInput punch,
            string sourceFormat,
            int debounceSeconds,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(punch);

            var parameters = new[]
            {
                SqlParameterHelper.InputString("@EmployeeCode", punch.EmployeeCode, 32),
                SqlParameterHelper.InputString("@DeviceId", punch.DeviceId, 64),
                SqlParameterHelper.InputDateTime2("@PunchTimeUtc", punch.PunchTimeUtc),
                SqlParameterHelper.InputString("@Direction", punch.Direction, 16),
                SqlParameterHelper.InputString("@SourceFormat", sourceFormat, 32),
                SqlParameterHelper.InputInt("@DebounceSeconds", debounceSeconds)
            };

            return await _sqlHelper
                .ExecuteScalarAsync<bool>("att.usp_ATT_Biometric_InsertWithDebounce", parameters, cancellationToken)
                .ConfigureAwait(false);
        }

        public Task<IReadOnlyList<BiometricPunchLogDto>> ListBiometricPunchesAsync(
            string? employeeCode = null,
            int maxRows = 100,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputString("@EmployeeCode", Normalize(employeeCode), 32),
                SqlParameterHelper.InputInt("@MaxRows", maxRows)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "att.usp_ATT_Biometric_List",
                static r => new BiometricPunchLogDto
                {
                    PunchLogId = r.GetInt64(r.GetOrdinal("PunchLogId")),
                    FacultyId = GetNullableInt64(r, "FacultyId"),
                    EmployeeCode = r.GetString(r.GetOrdinal("EmployeeCode")),
                    FacultyName = GetNullableString(r, "FacultyName"),
                    DeviceId = r.GetString(r.GetOrdinal("DeviceId")),
                    PunchTimeUtc = r.GetDateTime(r.GetOrdinal("PunchTimeUtc")),
                    Direction = r.GetString(r.GetOrdinal("Direction")),
                    SourceFormat = r.GetString(r.GetOrdinal("SourceFormat")),
                    ImportedAtUtc = r.GetDateTime(r.GetOrdinal("ImportedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        private static SqlParameter InputDate(string name, DateTime? value)
        {
            return new SqlParameter(name, SqlDbType.Date)
            {
                Direction = ParameterDirection.Input,
                Value = value.HasValue ? value.Value.Date : DBNull.Value
            };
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

        private static SqlParameter InputNullableDecimal(string name, decimal? value, byte precision, byte scale)
        {
            return new SqlParameter(name, SqlDbType.Decimal)
            {
                Precision = precision,
                Scale = scale,
                Direction = ParameterDirection.Input,
                Value = value.HasValue ? value.Value : DBNull.Value
            };
        }

        private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        private static string? GetNullableString(SqlDataReader reader, string col)
        {
            var i = reader.GetOrdinal(col);
            return reader.IsDBNull(i) ? null : reader.GetString(i);
        }

        private static long? GetNullableInt64(SqlDataReader reader, string col)
        {
            var i = reader.GetOrdinal(col);
            return reader.IsDBNull(i) ? null : reader.GetInt64(i);
        }

        private static DateTime? GetNullableDateTime(SqlDataReader reader, string col)
        {
            var i = reader.GetOrdinal(col);
            return reader.IsDBNull(i) ? null : reader.GetDateTime(i);
        }
    }
}
