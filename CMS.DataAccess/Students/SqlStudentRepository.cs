// Author: Anushka
// Date: 2026-12-03
// Purpose: ADO.NET stored procedure repository for Module 04 SIS (sis schema).

using System.Data;
using CMS.DataAccess.Core;
using CMS.Models.Common;
using CMS.Models.Students;

namespace CMS.DataAccess.Students
{
    public sealed class SqlStudentRepository : IStudentRepository
    {
        private readonly ISqlHelper _sqlHelper;

        public SqlStudentRepository(ISqlHelper sqlHelper)
        {
            ArgumentNullException.ThrowIfNull(sqlHelper);
            _sqlHelper = sqlHelper;
        }

        public Task<IReadOnlyList<StudentProfileDto>> ListStudentsAsync(
            string? searchTerm = null,
            long? programId = null,
            long? academicYearId = null,
            long? sectionId = null,
            int? semesterNumber = null,
            string? status = null,
            CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[sis].[usp_SIS_Student_List]",
                MapStudent,
                new[]
                {
                    SqlParameterHelper.InputString("@SearchTerm", searchTerm, 150),
                    SqlParameterHelper.InputBigInt("@ProgramId", programId),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", academicYearId),
                    SqlParameterHelper.InputBigInt("@SectionId", sectionId),
                    SqlParameterHelper.InputInt("@SemesterNumber", semesterNumber),
                    SqlParameterHelper.InputString("@Status", status, 24)
                },
                cancellationToken);
        }

        public Task<StudentProfileDto?> GetStudentByIdAsync(long? studentId = null, string? enrolmentNo = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteSingleAsync(
                "[sis].[usp_SIS_Student_GetById]",
                MapStudent,
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@EnrolmentNo", enrolmentNo, 32)
                },
                cancellationToken);
        }

        public async Task<long> UpsertStudentAsync(UpsertStudentRequest request, string? maskedAadhaar, string? aadhaarHashHex, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[sis].[usp_SIS_Student_Upsert]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StudentId", request.StudentId),
                    SqlParameterHelper.InputString("@EnrolmentNo", request.EnrolmentNo, 32),
                    SqlParameterHelper.InputString("@RollNo", request.RollNo, 32),
                    SqlParameterHelper.InputString("@ApaarAbcId", request.ApaarAbcId, 12),
                    SqlParameterHelper.InputBigInt("@UserId", request.UserId),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                    SqlParameterHelper.InputBigInt("@ProgramId", request.ProgramId),
                    SqlParameterHelper.InputBigInt("@SectionId", request.SectionId),
                    SqlParameterHelper.InputInt("@CurrentSemester", request.CurrentSemester),
                    SqlParameterHelper.InputString("@FullName", request.FullName, 150),
                    SqlParameterHelper.Input("@DateOfBirth", SqlDbType.Date, request.DateOfBirth.Date),
                    SqlParameterHelper.InputString("@Gender", request.Gender, 16),
                    SqlParameterHelper.InputString("@AdmissionCategory", request.AdmissionCategory, 24),
                    SqlParameterHelper.InputString("@Email", request.Email, 256),
                    SqlParameterHelper.InputString("@Mobile", request.Mobile, 20),
                    SqlParameterHelper.InputString("@GuardianName", request.GuardianName, 150),
                    SqlParameterHelper.InputString("@GuardianMobile", request.GuardianMobile, 20),
                    SqlParameterHelper.InputString("@MaskedAadhaar", maskedAadhaar, 20),
                    SqlParameterHelper.InputString("@AadhaarHashHex", aadhaarHashHex, 64),
                    SqlParameterHelper.InputString("@AddressLine", request.AddressLine, 250),
                    SqlParameterHelper.InputString("@City", request.City, 80),
                    SqlParameterHelper.InputString("@State", request.State, 80),
                    SqlParameterHelper.InputString("@Status", request.Status, 24)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<StudentEnrolmentContractResult> CreateFromAdmissionAsync(StudentEnrolmentContractRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteSingleAsync(
                "[sis].[usp_SIS_Student_CreateFromAdmission]",
                r => new StudentEnrolmentContractResult
                {
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    CreatedNew = r.GetBoolean(r.GetOrdinal("CreatedNew"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ApplicationId", request.ApplicationId),
                    SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                    SqlParameterHelper.InputBigInt("@ProgramId", request.ProgramId),
                    SqlParameterHelper.InputBigInt("@SectionId", request.SectionId),
                    SqlParameterHelper.InputInt("@SemesterNumber", request.SemesterNumber),
                    SqlParameterHelper.InputString("@FullName", request.FullName, 150),
                    SqlParameterHelper.Input("@DateOfBirth", SqlDbType.Date, request.DateOfBirth.Date),
                    SqlParameterHelper.InputString("@Gender", request.Gender, 16),
                    SqlParameterHelper.InputString("@AdmissionCategory", request.AdmissionCategory, 24),
                    SqlParameterHelper.InputString("@Email", request.Email, 256),
                    SqlParameterHelper.InputString("@Mobile", request.Mobile, 20),
                    SqlParameterHelper.InputString("@GuardianName", request.GuardianName, 150),
                    SqlParameterHelper.InputString("@GuardianMobile", request.GuardianMobile, 20),
                    SqlParameterHelper.InputString("@AddressLine", request.AddressLine, 250),
                    SqlParameterHelper.InputString("@City", request.City, 80),
                    SqlParameterHelper.InputString("@State", request.State, 80)
                },
                cancellationToken).ConfigureAwait(false) ?? new StudentEnrolmentContractResult();
        }

        public async Task<int> BulkPromoteAsync(BulkPromoteStudentsRequest request, long? actorUserId, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[sis].[usp_SIS_Student_BulkPromote]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@AcademicYearId", request.AcademicYearId),
                    SqlParameterHelper.InputBigInt("@ProgramId", request.ProgramId),
                    SqlParameterHelper.InputInt("@FromSemester", request.FromSemester),
                    SqlParameterHelper.InputInt("@ToSemester", request.ToSemester),
                    SqlParameterHelper.InputString("@Decision", request.Decision, 24),
                    SqlParameterHelper.InputBigInt("@SectionId", request.SectionId),
                    SqlParameterHelper.InputString("@Remarks", request.Remarks, 250),
                    SqlParameterHelper.InputBigInt("@PromotedByUserId", actorUserId)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public async Task<int> UpdateStatusAsync(long studentId, string status, CancellationToken cancellationToken = default)
        {
            return await _sqlHelper.ExecuteScalarAsync<int>(
                "[sis].[usp_SIS_Student_UpdateStatus]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@Status", status, 24)
                },
                cancellationToken).ConfigureAwait(false);
        }

        public Task<IReadOnlyList<CertificateRecordDto>> ListCertificatesAsync(long? studentId = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[sis].[usp_SIS_Certificate_List]",
                r => new CertificateRecordDto
                {
                    CertificateId = r.GetInt64(r.GetOrdinal("CertificateId")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    CertificateType = r.GetString(r.GetOrdinal("CertificateType")),
                    CertificateNo = r.GetString(r.GetOrdinal("CertificateNo")),
                    Purpose = r.IsDBNull(r.GetOrdinal("Purpose")) ? null : r.GetString(r.GetOrdinal("Purpose")),
                    Status = r.GetString(r.GetOrdinal("Status")),
                    IssuedByUserId = r.IsDBNull(r.GetOrdinal("IssuedByUserId")) ? null : r.GetInt64(r.GetOrdinal("IssuedByUserId")),
                    IssuedAtUtc = r.GetDateTime(r.GetOrdinal("IssuedAtUtc"))
                },
                new[] { SqlParameterHelper.InputBigInt("@StudentId", studentId) },
                cancellationToken);
        }

        public async Task<(long CertificateId, string CertificateNo)> IssueCertificateAsync(long studentId, string certificateType, string? purpose, long? issuedByUserId, CancellationToken cancellationToken = default)
        {
            var res = await _sqlHelper.ExecuteSingleAsync(
                "[sis].[usp_SIS_Certificate_Issue]",
                r => (r.GetInt64(r.GetOrdinal("CertificateId")), r.GetString(r.GetOrdinal("CertificateNo"))),
                new[]
                {
                    SqlParameterHelper.InputBigInt("@StudentId", studentId),
                    SqlParameterHelper.InputString("@CertificateType", certificateType, 24),
                    SqlParameterHelper.InputString("@Purpose", purpose, 250),
                    SqlParameterHelper.InputBigInt("@IssuedByUserId", issuedByUserId)
                },
                cancellationToken).ConfigureAwait(false);
            return res;
        }

        public Task<IReadOnlyList<ParentWardDto>> ListParentWardsAsync(long? parentUserId = null, long? studentId = null, CancellationToken cancellationToken = default)
        {
            return _sqlHelper.ExecuteReaderAsync(
                "[sis].[usp_SIS_ParentWard_List]",
                r => new ParentWardDto
                {
                    ParentMapId = r.GetInt64(r.GetOrdinal("ParentMapId")),
                    ParentUserId = r.GetInt64(r.GetOrdinal("ParentUserId")),
                    StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
                    EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
                    StudentName = r.GetString(r.GetOrdinal("StudentName")),
                    ProgramCode = r.GetString(r.GetOrdinal("ProgramCode")),
                    CurrentSemester = r.GetInt32(r.GetOrdinal("CurrentSemester")),
                    Relationship = r.GetString(r.GetOrdinal("Relationship")),
                    IsPrimary = r.GetBoolean(r.GetOrdinal("IsPrimary"))
                },
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ParentUserId", parentUserId),
                    SqlParameterHelper.InputBigInt("@StudentId", studentId)
                },
                cancellationToken);
        }

        public async Task<long> LinkParentWardAsync(LinkParentWardRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            return await _sqlHelper.ExecuteScalarAsync<long>(
                "[sis].[usp_SIS_ParentWard_Link]",
                new[]
                {
                    SqlParameterHelper.InputBigInt("@ParentUserId", request.ParentUserId),
                    SqlParameterHelper.InputBigInt("@StudentId", request.StudentId),
                    SqlParameterHelper.InputString("@Relationship", request.Relationship, 24),
                    SqlParameterHelper.InputBool("@IsPrimary", request.IsPrimary)
                },
                cancellationToken).ConfigureAwait(false);
        }

        private static StudentProfileDto MapStudent(IDataRecord r) => new()
        {
            StudentId = r.GetInt64(r.GetOrdinal("StudentId")),
            EnrolmentNo = r.GetString(r.GetOrdinal("EnrolmentNo")),
            RollNo = r.IsDBNull(r.GetOrdinal("RollNo")) ? null : r.GetString(r.GetOrdinal("RollNo")),
            ApaarAbcId = r.IsDBNull(r.GetOrdinal("ApaarAbcId")) ? null : r.GetString(r.GetOrdinal("ApaarAbcId")),
            UserId = r.IsDBNull(r.GetOrdinal("UserId")) ? null : r.GetInt64(r.GetOrdinal("UserId")),
            AcademicYearId = r.GetInt64(r.GetOrdinal("AcademicYearId")),
            YearCode = r.GetString(r.GetOrdinal("YearCode")),
            ProgramId = r.GetInt64(r.GetOrdinal("ProgramId")),
            ProgramCode = r.GetString(r.GetOrdinal("ProgramCode")),
            ProgramName = r.GetString(r.GetOrdinal("ProgramName")),
            SectionId = r.IsDBNull(r.GetOrdinal("SectionId")) ? null : r.GetInt64(r.GetOrdinal("SectionId")),
            SectionCode = r.IsDBNull(r.GetOrdinal("SectionCode")) ? null : r.GetString(r.GetOrdinal("SectionCode")),
            CurrentSemester = r.GetInt32(r.GetOrdinal("CurrentSemester")),
            FullName = r.GetString(r.GetOrdinal("FullName")),
            DateOfBirth = r.GetDateTime(r.GetOrdinal("DateOfBirth")),
            Gender = r.GetString(r.GetOrdinal("Gender")),
            AdmissionCategory = r.GetString(r.GetOrdinal("AdmissionCategory")),
            Email = r.GetString(r.GetOrdinal("Email")),
            Mobile = r.GetString(r.GetOrdinal("Mobile")),
            GuardianName = r.IsDBNull(r.GetOrdinal("GuardianName")) ? null : r.GetString(r.GetOrdinal("GuardianName")),
            GuardianMobile = r.IsDBNull(r.GetOrdinal("GuardianMobile")) ? null : r.GetString(r.GetOrdinal("GuardianMobile")),
            MaskedAadhaar = r.IsDBNull(r.GetOrdinal("MaskedAadhaar")) ? null : r.GetString(r.GetOrdinal("MaskedAadhaar")),
            City = r.IsDBNull(r.GetOrdinal("City")) ? null : r.GetString(r.GetOrdinal("City")),
            State = r.IsDBNull(r.GetOrdinal("State")) ? null : r.GetString(r.GetOrdinal("State")),
            Status = r.GetString(r.GetOrdinal("Status")),
            SourceApplicationId = r.IsDBNull(r.GetOrdinal("SourceApplicationId")) ? null : r.GetInt64(r.GetOrdinal("SourceApplicationId")),
            IsActive = r.GetBoolean(r.GetOrdinal("IsActive")),
            UpdatedAtUtc = r.GetDateTime(r.GetOrdinal("UpdatedAtUtc"))
        };
    }
}
