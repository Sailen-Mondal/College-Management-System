// Author: Anushka
// Date: 2026-12-03
// Purpose: Repository abstraction for Module 04 Student Information System stored procedures.

using CMS.Models.Common;
using CMS.Models.Students;

namespace CMS.DataAccess.Students
{
    public interface IStudentRepository
    {
        Task<IReadOnlyList<StudentProfileDto>> ListStudentsAsync(string? searchTerm = null, long? programId = null, long? academicYearId = null, long? sectionId = null, int? semesterNumber = null, string? status = null, CancellationToken cancellationToken = default);
        Task<StudentProfileDto?> GetStudentByIdAsync(long? studentId = null, string? enrolmentNo = null, CancellationToken cancellationToken = default);
        Task<long> UpsertStudentAsync(UpsertStudentRequest request, string? maskedAadhaar, string? aadhaarHashHex, CancellationToken cancellationToken = default);
        Task<StudentEnrolmentContractResult> CreateFromAdmissionAsync(StudentEnrolmentContractRequest request, CancellationToken cancellationToken = default);
        Task<int> BulkPromoteAsync(BulkPromoteStudentsRequest request, long? actorUserId, CancellationToken cancellationToken = default);
        Task<int> UpdateStatusAsync(long studentId, string status, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CertificateRecordDto>> ListCertificatesAsync(long? studentId = null, CancellationToken cancellationToken = default);
        Task<(long CertificateId, string CertificateNo)> IssueCertificateAsync(long studentId, string certificateType, string? purpose, long? issuedByUserId, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ParentWardDto>> ListParentWardsAsync(long? parentUserId = null, long? studentId = null, CancellationToken cancellationToken = default);
        Task<long> LinkParentWardAsync(LinkParentWardRequest request, CancellationToken cancellationToken = default);
    }
}
