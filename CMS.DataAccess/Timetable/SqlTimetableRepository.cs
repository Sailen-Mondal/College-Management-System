// Author: Anushka
// Date: 2026-12-02
// Purpose: ADO.NET repository executing tt.usp_TT_* stored procedures via ISqlHelper (FR-TT-01..04).

using System.Data;
using CMS.DataAccess.Core;
using CMS.Models.Timetable;
using Microsoft.Data.SqlClient;

namespace CMS.DataAccess.Timetable
{
    public sealed class SqlTimetableRepository : ITimetableRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlTimetableRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<IReadOnlyList<PeriodSlotDto>> ListPeriodSlotsAsync(
            long? academicYearId = null,
            bool? activeOnly = null,
            bool includeBreaks = true,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly),
                SqlParameterHelper.InputBool("@IncludeBreaks", includeBreaks)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "tt.usp_TT_PeriodSlot_List",
                static reader => new PeriodSlotDto
                {
                    PeriodSlotId = reader.GetInt64(reader.GetOrdinal("PeriodSlotId")),
                    AcademicYearId = GetNullableInt64(reader, "AcademicYearId"),
                    YearCode = GetNullableString(reader, "YearCode"),
                    SlotCode = reader.GetString(reader.GetOrdinal("SlotCode")),
                    SlotName = reader.GetString(reader.GetOrdinal("SlotName")),
                    ShiftName = reader.GetString(reader.GetOrdinal("ShiftName")),
                    PeriodNumber = reader.GetInt32(reader.GetOrdinal("PeriodNumber")),
                    StartTime = reader.GetTimeSpan(reader.GetOrdinal("StartTime")),
                    EndTime = reader.GetTimeSpan(reader.GetOrdinal("EndTime")),
                    IsBreak = reader.GetBoolean(reader.GetOrdinal("IsBreak")),
                    WorkingDaysCsv = reader.GetString(reader.GetOrdinal("WorkingDaysCsv")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                    CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                    UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        public async Task<long> UpsertPeriodSlotAsync(
            UpsertPeriodSlotRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@PeriodSlotId", request.PeriodSlotId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.InputString("@SlotCode", request.SlotCode, 16),
                SqlParameterHelper.InputString("@SlotName", request.SlotName, 80),
                SqlParameterHelper.InputString("@ShiftName", request.ShiftName, 32),
                SqlParameterHelper.InputInt("@PeriodNumber", request.PeriodNumber),
                InputTime("@StartTime", request.StartTime),
                InputTime("@EndTime", request.EndTime),
                SqlParameterHelper.InputBool("@IsBreak", request.IsBreak),
                SqlParameterHelper.InputString("@WorkingDaysCsv", request.WorkingDaysCsv, 32),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<long>("tt.usp_TT_PeriodSlot_Upsert", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public Task<IReadOnlyList<RoomDto>> ListRoomsAsync(
            long? departmentId = null,
            string? roomType = null,
            bool? activeOnly = null,
            string? searchTerm = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputString("@RoomType", NormalizeFilter(roomType), 24),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly),
                SqlParameterHelper.InputString("@SearchTerm", NormalizeFilter(searchTerm), 100)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "tt.usp_TT_Room_List",
                static reader => new RoomDto
                {
                    RoomId = reader.GetInt64(reader.GetOrdinal("RoomId")),
                    DepartmentId = GetNullableInt64(reader, "DepartmentId"),
                    DepartmentCode = GetNullableString(reader, "DepartmentCode"),
                    DepartmentName = GetNullableString(reader, "DepartmentName"),
                    RoomCode = reader.GetString(reader.GetOrdinal("RoomCode")),
                    RoomName = reader.GetString(reader.GetOrdinal("RoomName")),
                    BuildingName = reader.GetString(reader.GetOrdinal("BuildingName")),
                    FloorLabel = GetNullableString(reader, "FloorLabel"),
                    RoomType = reader.GetString(reader.GetOrdinal("RoomType")),
                    Capacity = reader.GetInt32(reader.GetOrdinal("Capacity")),
                    HasProjector = reader.GetBoolean(reader.GetOrdinal("HasProjector")),
                    HasComputers = reader.GetBoolean(reader.GetOrdinal("HasComputers")),
                    IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                    CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                    UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
                },
                parameters,
                cancellationToken);
        }

        public async Task<long> UpsertRoomAsync(
            UpsertRoomRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@RoomId", request.RoomId),
                SqlParameterHelper.InputBigInt("@DepartmentId", request.DepartmentId),
                SqlParameterHelper.InputString("@RoomCode", request.RoomCode, 32),
                SqlParameterHelper.InputString("@RoomName", request.RoomName, 120),
                SqlParameterHelper.InputString("@BuildingName", request.BuildingName, 80),
                SqlParameterHelper.InputString("@FloorLabel", request.FloorLabel, 32),
                SqlParameterHelper.InputString("@RoomType", request.RoomType, 24),
                SqlParameterHelper.InputInt("@Capacity", request.Capacity),
                SqlParameterHelper.InputBool("@HasProjector", request.HasProjector),
                SqlParameterHelper.InputBool("@HasComputers", request.HasComputers),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<long>("tt.usp_TT_Room_Upsert", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public Task<SectionLookupDto?> GetSectionLookupAsync(
            long sectionId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@SectionId", sectionId)
            };

            return _sqlHelper.ExecuteSingleAsync(
                "tt.usp_TT_SectionLookup_GetById",
                static reader => new SectionLookupDto
                {
                    SectionId = reader.GetInt64(reader.GetOrdinal("SectionId")),
                    ProgramId = reader.GetInt64(reader.GetOrdinal("ProgramId")),
                    DepartmentId = reader.GetInt64(reader.GetOrdinal("DepartmentId")),
                    DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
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

        public Task<IReadOnlyList<TimetableEntryDto>> ListEntriesAsync(
            long? academicYearId = null,
            int? semesterNumber = null,
            long? sectionId = null,
            long? facultyId = null,
            long? roomId = null,
            long? departmentId = null,
            int? dayOfWeek = null,
            string? electiveGroupCode = null,
            bool? activeOnly = true,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputInt("@SemesterNumber", semesterNumber),
                SqlParameterHelper.InputBigInt("@SectionId", sectionId),
                SqlParameterHelper.InputBigInt("@FacultyId", facultyId),
                SqlParameterHelper.InputBigInt("@RoomId", roomId),
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                InputTinyInt("@DayOfWeek", dayOfWeek),
                SqlParameterHelper.InputString("@ElectiveGroupCode", NormalizeFilter(electiveGroupCode), 32),
                SqlParameterHelper.InputBool("@ActiveOnly", activeOnly)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "tt.usp_TT_TimetableEntry_List",
                MapEntry,
                parameters,
                cancellationToken);
        }

        public Task<TimetableEntryDto?> GetEntryByIdAsync(
            long timetableEntryId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@TimetableEntryId", timetableEntryId)
            };

            return _sqlHelper.ExecuteSingleAsync(
                "tt.usp_TT_TimetableEntry_GetById",
                MapEntry,
                parameters,
                cancellationToken);
        }

        public async Task<long> UpsertEntryAsync(
            UpsertTimetableEntryRequest request,
            long? createdByUserId,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@TimetableEntryId", request.TimetableEntryId),
                SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                SqlParameterHelper.InputBigInt("@SemesterId", request.SemesterId),
                SqlParameterHelper.InputInt("@SemesterNumber", request.SemesterNumber),
                SqlParameterHelper.InputBigInt("@SectionId", request.SectionId),
                SqlParameterHelper.InputBigInt("@CourseId", request.CourseId),
                SqlParameterHelper.InputBigInt("@FacultyId", request.FacultyId),
                SqlParameterHelper.InputBigInt("@RoomId", request.RoomId),
                SqlParameterHelper.InputBigInt("@PeriodSlotId", request.PeriodSlotId),
                InputTinyInt("@DayOfWeek", request.DayOfWeek),
                SqlParameterHelper.InputString("@SessionType", request.SessionType, 24),
                SqlParameterHelper.InputString("@LabBatchCode", request.LabBatchCode, 16),
                SqlParameterHelper.InputString("@ElectiveGroupCode", request.ElectiveGroupCode, 32),
                InputDate("@EffectiveFrom", request.EffectiveFrom),
                InputDate("@EffectiveTo", request.EffectiveTo),
                SqlParameterHelper.InputString("@Remarks", request.Remarks, 300),
                SqlParameterHelper.InputBool("@IsActive", request.IsActive),
                SqlParameterHelper.InputBigInt("@CreatedByUserId", createdByUserId)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<long>("tt.usp_TT_TimetableEntry_Upsert", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public async Task<int> SetEntryStatusAsync(
            long timetableEntryId,
            bool isActive,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@TimetableEntryId", timetableEntryId),
                SqlParameterHelper.InputBool("@IsActive", isActive)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<int>("tt.usp_TT_TimetableEntry_SetStatus", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public Task<IReadOnlyList<TimetableSubstituteDto>> ListSubstitutesAsync(
            long? academicYearId = null,
            long? departmentId = null,
            long? originalFacultyId = null,
            long? substituteFacultyId = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            string? status = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                SqlParameterHelper.InputBigInt("@DepartmentId", departmentId),
                SqlParameterHelper.InputBigInt("@OriginalFacultyId", originalFacultyId),
                SqlParameterHelper.InputBigInt("@SubstituteFacultyId", substituteFacultyId),
                InputDate("@FromDate", fromDate),
                InputDate("@ToDate", toDate),
                SqlParameterHelper.InputString("@Status", NormalizeFilter(status), 24)
            };

            return _sqlHelper.ExecuteReaderAsync(
                "tt.usp_TT_Substitute_List",
                MapSubstitute,
                parameters,
                cancellationToken);
        }

        public Task<TimetableSubstituteDto?> GetSubstituteByIdAsync(
            long substituteAssignmentId,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@SubstituteAssignmentId", substituteAssignmentId)
            };

            return _sqlHelper.ExecuteSingleAsync(
                "tt.usp_TT_Substitute_GetById",
                MapSubstitute,
                parameters,
                cancellationToken);
        }

        public async Task<long> AssignSubstituteAsync(
            AssignSubstituteRequest request,
            long? leaveRequestId,
            long? assignedByUserId,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@TimetableEntryId", request.TimetableEntryId),
                SqlParameterHelper.Input("@SubstitutionDate", SqlDbType.Date, request.SubstitutionDate.Date),
                SqlParameterHelper.InputBigInt("@SubstituteFacultyId", request.SubstituteFacultyId),
                SqlParameterHelper.InputBigInt("@LeaveRequestId", leaveRequestId),
                SqlParameterHelper.InputString("@Remarks", request.Remarks, 300),
                SqlParameterHelper.InputBigInt("@AssignedByUserId", assignedByUserId)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<long>("tt.usp_TT_Substitute_Assign", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public async Task<int> UpdateSubstituteStatusAsync(
            long substituteAssignmentId,
            string status,
            string? remarks = null,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@SubstituteAssignmentId", substituteAssignmentId),
                SqlParameterHelper.InputString("@Status", status, 24),
                SqlParameterHelper.InputString("@Remarks", remarks, 300)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteScalarAsync<int>("tt.usp_TT_Substitute_UpdateStatus", parameters, cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        public async Task<IReadOnlyList<AvailableSubstituteDto>> ListAvailableSubstitutesAsync(
            long timetableEntryId,
            DateTime substitutionDate,
            CancellationToken cancellationToken = default)
        {
            var parameters = new[]
            {
                SqlParameterHelper.InputBigInt("@TimetableEntryId", timetableEntryId),
                SqlParameterHelper.Input("@SubstitutionDate", SqlDbType.Date, substitutionDate.Date)
            };

            try
            {
                return await _sqlHelper
                    .ExecuteReaderAsync(
                        "tt.usp_TT_AvailableSubstitutes_List",
                        static reader => new AvailableSubstituteDto
                        {
                            FacultyId = reader.GetInt64(reader.GetOrdinal("FacultyId")),
                            EmployeeCode = reader.GetString(reader.GetOrdinal("EmployeeCode")),
                            FullName = reader.GetString(reader.GetOrdinal("FullName")),
                            Designation = reader.GetString(reader.GetOrdinal("Designation")),
                            DepartmentId = reader.GetInt64(reader.GetOrdinal("DepartmentId")),
                            DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                            Email = reader.GetString(reader.GetOrdinal("Email"))
                        },
                        parameters,
                        cancellationToken)
                    .ConfigureAwait(false);
            }
            catch (SqlException ex)
            {
                throw TranslateSqlException(ex);
            }
        }

        private static TimetableEntryDto MapEntry(SqlDataReader reader)
        {
            return new TimetableEntryDto
            {
                TimetableEntryId = reader.GetInt64(reader.GetOrdinal("TimetableEntryId")),
                AcademicYearId = reader.GetInt64(reader.GetOrdinal("AcademicYearId")),
                YearCode = reader.GetString(reader.GetOrdinal("YearCode")),
                SemesterId = GetNullableInt64(reader, "SemesterId"),
                SemesterNumber = reader.GetInt32(reader.GetOrdinal("SemesterNumber")),
                SectionId = reader.GetInt64(reader.GetOrdinal("SectionId")),
                SectionCode = reader.GetString(reader.GetOrdinal("SectionCode")),
                ProgramId = reader.GetInt64(reader.GetOrdinal("ProgramId")),
                ProgramCode = reader.GetString(reader.GetOrdinal("ProgramCode")),
                DepartmentId = reader.GetInt64(reader.GetOrdinal("DepartmentId")),
                DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                CourseId = reader.GetInt64(reader.GetOrdinal("CourseId")),
                CourseCode = reader.GetString(reader.GetOrdinal("CourseCode")),
                CourseTitle = reader.GetString(reader.GetOrdinal("CourseTitle")),
                CourseType = reader.GetString(reader.GetOrdinal("CourseType")),
                FacultyId = reader.GetInt64(reader.GetOrdinal("FacultyId")),
                FacultyEmployeeCode = reader.GetString(reader.GetOrdinal("FacultyEmployeeCode")),
                FacultyName = reader.GetString(reader.GetOrdinal("FacultyName")),
                FacultyEmail = GetNullableString(reader, "FacultyEmail"),
                RoomId = reader.GetInt64(reader.GetOrdinal("RoomId")),
                RoomCode = reader.GetString(reader.GetOrdinal("RoomCode")),
                RoomName = reader.GetString(reader.GetOrdinal("RoomName")),
                RoomType = reader.GetString(reader.GetOrdinal("RoomType")),
                PeriodSlotId = reader.GetInt64(reader.GetOrdinal("PeriodSlotId")),
                SlotCode = reader.GetString(reader.GetOrdinal("SlotCode")),
                SlotName = reader.GetString(reader.GetOrdinal("SlotName")),
                PeriodNumber = reader.GetInt32(reader.GetOrdinal("PeriodNumber")),
                StartTime = reader.GetTimeSpan(reader.GetOrdinal("StartTime")),
                EndTime = reader.GetTimeSpan(reader.GetOrdinal("EndTime")),
                DayOfWeek = reader.GetByte(reader.GetOrdinal("DayOfWeek")),
                SessionType = reader.GetString(reader.GetOrdinal("SessionType")),
                LabBatchCode = reader.GetString(reader.GetOrdinal("LabBatchCode")),
                ElectiveGroupCode = GetNullableString(reader, "ElectiveGroupCode"),
                EffectiveFrom = GetNullableDateTime(reader, "EffectiveFrom"),
                EffectiveTo = GetNullableDateTime(reader, "EffectiveTo"),
                Remarks = GetNullableString(reader, "Remarks"),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive")),
                CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
            };
        }

        private static TimetableSubstituteDto MapSubstitute(SqlDataReader reader)
        {
            return new TimetableSubstituteDto
            {
                SubstituteAssignmentId = reader.GetInt64(reader.GetOrdinal("SubstituteAssignmentId")),
                TimetableEntryId = reader.GetInt64(reader.GetOrdinal("TimetableEntryId")),
                LeaveRequestId = GetNullableInt64(reader, "LeaveRequestId"),
                SubstitutionDate = reader.GetDateTime(reader.GetOrdinal("SubstitutionDate")),
                AcademicYearId = reader.GetInt64(reader.GetOrdinal("AcademicYearId")),
                YearCode = reader.GetString(reader.GetOrdinal("YearCode")),
                SemesterNumber = reader.GetInt32(reader.GetOrdinal("SemesterNumber")),
                SectionId = reader.GetInt64(reader.GetOrdinal("SectionId")),
                SectionCode = reader.GetString(reader.GetOrdinal("SectionCode")),
                ProgramCode = reader.GetString(reader.GetOrdinal("ProgramCode")),
                DepartmentId = reader.GetInt64(reader.GetOrdinal("DepartmentId")),
                DepartmentCode = reader.GetString(reader.GetOrdinal("DepartmentCode")),
                CourseId = reader.GetInt64(reader.GetOrdinal("CourseId")),
                CourseCode = reader.GetString(reader.GetOrdinal("CourseCode")),
                CourseTitle = reader.GetString(reader.GetOrdinal("CourseTitle")),
                RoomId = reader.GetInt64(reader.GetOrdinal("RoomId")),
                RoomCode = reader.GetString(reader.GetOrdinal("RoomCode")),
                PeriodSlotId = reader.GetInt64(reader.GetOrdinal("PeriodSlotId")),
                SlotCode = reader.GetString(reader.GetOrdinal("SlotCode")),
                SlotName = reader.GetString(reader.GetOrdinal("SlotName")),
                StartTime = reader.GetTimeSpan(reader.GetOrdinal("StartTime")),
                EndTime = reader.GetTimeSpan(reader.GetOrdinal("EndTime")),
                DayOfWeek = reader.GetByte(reader.GetOrdinal("DayOfWeek")),
                LabBatchCode = reader.GetString(reader.GetOrdinal("LabBatchCode")),
                OriginalFacultyId = reader.GetInt64(reader.GetOrdinal("OriginalFacultyId")),
                OriginalFacultyName = reader.GetString(reader.GetOrdinal("OriginalFacultyName")),
                SubstituteFacultyId = reader.GetInt64(reader.GetOrdinal("SubstituteFacultyId")),
                SubstituteFacultyName = reader.GetString(reader.GetOrdinal("SubstituteFacultyName")),
                SubstituteFacultyEmail = GetNullableString(reader, "SubstituteFacultyEmail"),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                Remarks = GetNullableString(reader, "Remarks"),
                AssignedByUserId = GetNullableInt64(reader, "AssignedByUserId"),
                CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
            };
        }

        private static Exception TranslateSqlException(SqlException ex)
        {
            return ex.Number switch
            {
                50111 => new TimetableClashException(ex.Message, new[] { new TimetableClashItemDto { ClashType = TimetableEntityConstants.ClashFaculty, Description = ex.Message } }, ex),
                50112 => new TimetableClashException(ex.Message, new[] { new TimetableClashItemDto { ClashType = TimetableEntityConstants.ClashRoom, Description = ex.Message } }, ex),
                50113 => new TimetableClashException(ex.Message, new[] { new TimetableClashItemDto { ClashType = TimetableEntityConstants.ClashSectionBatch, Description = ex.Message } }, ex),
                50114 => new TimetableClashException(ex.Message, new[] { new TimetableClashItemDto { ClashType = TimetableEntityConstants.ClashElectiveCohort, Description = ex.Message } }, ex),
                50125 or 50126 => new TimetableClashException(ex.Message, new[] { new TimetableClashItemDto { ClashType = TimetableEntityConstants.ClashSubstituteSlot, Description = ex.Message } }, ex),
                50120 or 50129 => new KeyNotFoundException(ex.Message, ex),
                50101 or 50102 or 50105 or 50106 or 50121 or 50123 => new ArgumentException(ex.Message, ex),
                >= 50100 and <= 50199 => new InvalidOperationException(ex.Message, ex),
                2601 or 2627 => new InvalidOperationException("A duplicate timetable record already exists with the same unique key.", ex),
                _ => ex
            };
        }

        private static SqlParameter InputTime(string name, TimeSpan value)
        {
            return new SqlParameter(name, SqlDbType.Time)
            {
                Direction = ParameterDirection.Input,
                Scale = 0,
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

        private static SqlParameter InputTinyInt(string name, int? value)
        {
            return new SqlParameter(name, SqlDbType.TinyInt)
            {
                Direction = ParameterDirection.Input,
                Value = value.HasValue ? (byte)value.Value : DBNull.Value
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

        private static DateTime? GetNullableDateTime(SqlDataReader reader, string columnName)
        {
            var ordinal = reader.GetOrdinal(columnName);
            return reader.IsDBNull(ordinal) ? null : reader.GetDateTime(ordinal);
        }
    }
}
