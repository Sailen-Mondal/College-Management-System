// Author: Anushka
// Date: 2026-12-03
// Purpose: Service contracts for Module 04 Student Information System (FR-STU-01..06).

using CMS.Models.Students;

namespace CMS.Business.Students
{
    public interface IStudentService
    {
        Task<IReadOnlyList<StudentProfileDto>> ListStudentsAsync(string? searchTerm = null, long? programId = null, long? academicYearId = null, long? sectionId = null, int? semesterNumber = null, string? status = null, CancellationToken cancellationToken = default);
        Task<StudentProfileDto> GetStudentByIdAsync(long studentId, CancellationToken cancellationToken = default);
        Task<Student360Dto> GetStudent360Async(long studentId, CancellationToken cancellationToken = default);
        Task<long> UpsertStudentAsync(UpsertStudentRequest request, CancellationToken cancellationToken = default);
        Task<int> BulkPromoteAsync(BulkPromoteStudentsRequest request, CancellationToken cancellationToken = default);
        Task<int> UpdateStatusAsync(long studentId, UpdateStudentStatusRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<CertificateRecordDto>> ListCertificatesAsync(long? studentId = null, CancellationToken cancellationToken = default);
        Task<(byte[] PdfBytes, string CertificateNo)> IssueCertificatePdfAsync(IssueCertificateRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<ParentWardDto>> ListParentWardsAsync(long? parentUserId = null, CancellationToken cancellationToken = default);
        Task<long> LinkParentWardAsync(LinkParentWardRequest request, CancellationToken cancellationToken = default);
        Task<byte[]> ExportStudentsExcelAsync(string? searchTerm = null, long? programId = null, long? academicYearId = null, CancellationToken cancellationToken = default);
    }
}
