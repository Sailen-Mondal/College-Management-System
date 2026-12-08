// Author: Anushka
// Date: 2026-12-03
// Purpose: SIS business logic handling Aadhaar masking/blind-index, APAAR validation, bulk promotion, QuestPDF certificates, and Student 360 aggregation.

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using CMS.Business.Attendance;
using CMS.Business.Common;
using CMS.DataAccess.HostelTransport;
using CMS.DataAccess.Library;
using CMS.DataAccess.MasterData;
using CMS.DataAccess.Students;
using CMS.Models.Common;
using CMS.Models.Students;

namespace CMS.Business.Students
{
    public sealed class StudentService : IStudentService, IStudentEnrolmentService
    {
        private static readonly Regex ApaarRegex = new(@"^\d{12}$", RegexOptions.Compiled);

        private readonly IStudentRepository _repository;
        private readonly IPdfDocumentRenderer _pdfRenderer;
        private readonly IExcelExporter _excelExporter;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;
        private readonly IAttendanceEligibilityReader? _attendanceReader;
        private readonly IFeeDuesGateway? _feeDuesGateway;
        private readonly ILibraryRepository? _libraryRepository;
        private readonly IHostelTransportRepository? _htRepository;
        private readonly IMasterDataRepository? _masterDataRepository;

        public StudentService(
            IStudentRepository repository,
            IPdfDocumentRenderer pdfRenderer,
            IExcelExporter excelExporter,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null,
            IAttendanceEligibilityReader? attendanceReader = null,
            IFeeDuesGateway? feeDuesGateway = null,
            ILibraryRepository? libraryRepository = null,
            IHostelTransportRepository? htRepository = null,
            IMasterDataRepository? masterDataRepository = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentNullException.ThrowIfNull(pdfRenderer);
            ArgumentNullException.ThrowIfNull(excelExporter);

            _repository = repository;
            _pdfRenderer = pdfRenderer;
            _excelExporter = excelExporter;
            _currentUser = currentUser;
            _auditService = auditService;
            _attendanceReader = attendanceReader;
            _feeDuesGateway = feeDuesGateway;
            _libraryRepository = libraryRepository;
            _htRepository = htRepository;
            _masterDataRepository = masterDataRepository;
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
            EnsureStaffReader();
            return _repository.ListStudentsAsync(searchTerm, programId, academicYearId, sectionId, semesterNumber, status, cancellationToken);
        }

        public async Task<StudentProfileDto> GetStudentByIdAsync(long studentId, CancellationToken cancellationToken = default)
        {
            await EnsureStudentReadAccessAsync(studentId, cancellationToken).ConfigureAwait(false);
            var student = await _repository.GetStudentByIdAsync(studentId, null, cancellationToken).ConfigureAwait(false);
            return student ?? throw new KeyNotFoundException($"Student {studentId} was not found.");
        }

        public async Task<Student360Dto> GetStudent360Async(long studentId, CancellationToken cancellationToken = default)
        {
            var student = await GetStudentByIdAsync(studentId, cancellationToken).ConfigureAwait(false);
            var dto = new Student360Dto { Student = student };

            if (_attendanceReader != null)
            {
                dto.AttendanceSummary = (await _attendanceReader.GetExamEligibilitySummaryAsync(student.AcademicYearId, student.CurrentSemester, null, studentId, cancellationToken).ConfigureAwait(false)).ToList();
            }

            if (_feeDuesGateway != null)
            {
                dto.FeeEligibility = await _feeDuesGateway.CheckStudentEligibilityAsync(studentId, student.AcademicYearId, cancellationToken).ConfigureAwait(false);
            }

            if (_libraryRepository != null)
            {
                dto.LibraryLoans = (await _libraryRepository.ListLoansAsync(studentId: studentId, cancellationToken: cancellationToken).ConfigureAwait(false)).ToList();
                dto.LibraryFines = (await _libraryRepository.ListFinesAsync(studentId: studentId, cancellationToken: cancellationToken).ConfigureAwait(false)).ToList();
            }

            if (_htRepository != null)
            {
                dto.HostelAllocations = (await _htRepository.ListHostelAllocationsAsync(studentId: studentId, cancellationToken: cancellationToken).ConfigureAwait(false)).ToList();
                dto.TransportAllocations = (await _htRepository.ListTransportAllocationsAsync(studentId: studentId, cancellationToken: cancellationToken).ConfigureAwait(false)).ToList();
            }

            dto.Certificates = (await _repository.ListCertificatesAsync(studentId, cancellationToken).ConfigureAwait(false)).ToList();
            return dto;
        }

        public async Task<long> UpsertStudentAsync(UpsertStudentRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureSisAdmin();

            if (!string.IsNullOrWhiteSpace(request.ApaarAbcId) && !ApaarRegex.IsMatch(request.ApaarAbcId.Trim()))
            {
                throw new ArgumentException("APAAR / ABC ID must be a valid 12-digit numeric identifier.", nameof(request));
            }

            if (!StudentConstants.LifecycleStatuses.Contains(request.Status, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Invalid student lifecycle status.", nameof(request));
            }

            string? maskedAadhaar = null;
            string? aadhaarHash = null;
            if (!string.IsNullOrWhiteSpace(request.AadhaarNumber))
            {
                var digits = new string(request.AadhaarNumber.Where(char.IsDigit).ToArray());
                if (digits.Length != 12)
                {
                    throw new ArgumentException("Aadhaar number must contain exactly 12 digits.", nameof(request));
                }
                maskedAadhaar = "XXXX-XXXX-" + digits[^4..];
                aadhaarHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(digits)));
            }

            var id = await _repository.UpsertStudentAsync(request, maskedAadhaar, aadhaarHash, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync(request.StudentId.HasValue ? "UPDATE" : "CREATE", "sis.Students", id, new { request.EnrolmentNo, request.FullName, request.Status }, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<StudentEnrolmentContractResult> CreateOrGetFromAdmissionAsync(StudentEnrolmentContractRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            var result = await _repository.CreateFromAdmissionAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("ENROL_FROM_ADMISSION", "sis.Students", result.StudentId, result, cancellationToken).ConfigureAwait(false);
            return result;
        }

        public async Task<int> BulkPromoteAsync(BulkPromoteStudentsRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureSisAdmin();

            if (!StudentConstants.PromotionDecisions.Contains(request.Decision, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Decision must be Promoted, Detained, or PassedOut.", nameof(request));
            }

            var affected = await _repository.BulkPromoteAsync(request, _currentUser?.UserId, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("BULK_PROMOTE", "sis.StudentPromotions", request.ProgramId, new { request.FromSemester, request.ToSemester, request.Decision, Affected = affected }, cancellationToken).ConfigureAwait(false);
            return affected;
        }

        public async Task<int> UpdateStatusAsync(long studentId, UpdateStudentStatusRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureSisAdmin();

            if (!StudentConstants.LifecycleStatuses.Contains(request.Status, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Invalid student lifecycle status.", nameof(request));
            }

            var rows = await _repository.UpdateStatusAsync(studentId, request.Status, cancellationToken).ConfigureAwait(false);
            if (rows == 0)
            {
                throw new KeyNotFoundException($"Student {studentId} was not found.");
            }
            await TryAuditAsync("STATUS_CHANGE", "sis.Students", studentId, request, cancellationToken).ConfigureAwait(false);
            return rows;
        }

        public async Task<IReadOnlyList<CertificateRecordDto>> ListCertificatesAsync(long? studentId = null, CancellationToken cancellationToken = default)
        {
            if (IsStudentOrParentOnly())
            {
                var scoped = await ResolveSelfOrWardStudentIdAsync(studentId, cancellationToken).ConfigureAwait(false);
                studentId = scoped;
            }
            else
            {
                EnsureStaffReader();
            }
            return await _repository.ListCertificatesAsync(studentId, cancellationToken).ConfigureAwait(false);
        }

        public async Task<(byte[] PdfBytes, string CertificateNo)> IssueCertificatePdfAsync(IssueCertificateRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            if (!StudentConstants.CertificateTypes.Contains(request.CertificateType, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("CertificateType must be IDCard, Bonafide, Transfer, or Character.", nameof(request));
            }

            await EnsureStudentReadAccessAsync(request.StudentId, cancellationToken).ConfigureAwait(false);
            if (IsStudentOrParentOnly() && !string.Equals(request.CertificateType, "IDCard", StringComparison.OrdinalIgnoreCase) && !string.Equals(request.CertificateType, "Bonafide", StringComparison.OrdinalIgnoreCase))
            {
                throw new UnauthorizedAccessException("Students may only self-download ID Card or Bonafide certificates; Transfer/Character requires Registrar issue.");
            }

            var student = await _repository.GetStudentByIdAsync(request.StudentId, null, cancellationToken).ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Student {request.StudentId} was not found.");

            var (certId, certNo) = await _repository.IssueCertificateAsync(request.StudentId, request.CertificateType, request.Purpose, _currentUser?.UserId, cancellationToken).ConfigureAwait(false);

            var institutionName = await ResolveInstitutionNameAsync(cancellationToken).ConfigureAwait(false);
            var pdf = _pdfRenderer.RenderDocument(new PdfDocumentRequest
            {
                Title = $"{request.CertificateType} Certificate",
                Subtitle = $"Certificate No: {certNo} | Enrolment: {student.EnrolmentNo}",
                InstitutionName = institutionName,
                GeneratedBy = _currentUser?.Username ?? "Registrar Office",
                BodyParagraphs = new[]
                {
                    $"This certifies that {student.FullName} (Enrolment No: {student.EnrolmentNo}, APAAR/ABC: {student.ApaarAbcId ?? "N/A"}) is recorded in program {student.ProgramName} ({student.YearCode}), Semester {student.CurrentSemester} with status {student.Status}.",
                    $"Guardian: {student.GuardianName ?? "N/A"} | City: {student.City ?? "N/A"} | Purpose: {request.Purpose ?? "Official Academic Record"}"
                },
                Columns = new[] { "Field", "Value" },
                Rows = new[]
                {
                    new[] { "Certificate No", certNo },
                    new[] { "Student Name", student.FullName },
                    new[] { "Enrolment No", student.EnrolmentNo },
                    new[] { "Program / Sem", $"{student.ProgramCode} - Sem {student.CurrentSemester}" },
                    new[] { "Issued On", DateTime.UtcNow.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture) }
                },
                FooterNote = "Electronically verified under College Management System."
            });

            await TryAuditAsync("ISSUE_CERTIFICATE", "sis.CertificateRequests", certId, new { certNo, request.StudentId, request.CertificateType }, cancellationToken).ConfigureAwait(false);
            return (pdf, certNo);
        }

        public async Task<IReadOnlyList<ParentWardDto>> ListParentWardsAsync(long? parentUserId = null, CancellationToken cancellationToken = default)
        {
            if (_currentUser != null && _currentUser.IsAuthenticated && _currentUser.IsInRole(SecurityConstants.PARENT)
                && !_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR))
            {
                parentUserId = _currentUser.UserId;
            }
            else
            {
                EnsureStaffReader();
            }

            return await _repository.ListParentWardsAsync(parentUserId, null, cancellationToken).ConfigureAwait(false);
        }

        public async Task<long> LinkParentWardAsync(LinkParentWardRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureSisAdmin();
            var id = await _repository.LinkParentWardAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("LINK_PARENT_WARD", "sis.ParentStudentMap", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public async Task<byte[]> ExportStudentsExcelAsync(string? searchTerm = null, long? programId = null, long? academicYearId = null, CancellationToken cancellationToken = default)
        {
            var rows = await ListStudentsAsync(searchTerm, programId, academicYearId, null, null, null, cancellationToken).ConfigureAwait(false);
            return _excelExporter.Export(new ExcelExportRequest
            {
                SheetName = "SIS_Students",
                Title = "Student Information System Directory",
                Headers = new[] { "EnrolmentNo", "RollNo", "Name", "Program", "Sem", "Category", "Email", "Mobile", "Status", "APAAR_ABC" },
                Rows = rows.Select(s => (IReadOnlyList<object?>)new object?[]
                {
                    s.EnrolmentNo, s.RollNo, s.FullName, s.ProgramCode, s.CurrentSemester, s.AdmissionCategory, s.Email, s.Mobile, s.Status, s.ApaarAbcId
                }).ToList()
            });
        }

        private void EnsureStaffReader()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required to query student directory.");
            }

            if (!_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.HOD, SecurityConstants.FACULTY, SecurityConstants.EXAM_CONTROLLER, SecurityConstants.ACCOUNTANT, SecurityConstants.LIBRARIAN, SecurityConstants.WARDEN))
            {
                throw new UnauthorizedAccessException("Staff role is required to query student directory.");
            }
        }

        private void EnsureSisAdmin()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required for SIS modifications.");
            }

            if (!_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR))
            {
                throw new UnauthorizedAccessException("Registrar or Admin role is required for SIS modifications.");
            }
        }

        private bool IsStudentOrParentOnly()
        {
            return _currentUser != null
                && _currentUser.IsAuthenticated
                && _currentUser.HasAnyRole(SecurityConstants.STUDENT, SecurityConstants.PARENT)
                && !_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.HOD, SecurityConstants.FACULTY, SecurityConstants.EXAM_CONTROLLER);
        }

        private async Task EnsureStudentReadAccessAsync(long studentId, CancellationToken cancellationToken)
        {
            if (!IsStudentOrParentOnly())
            {
                return;
            }
            await ResolveSelfOrWardStudentIdAsync(studentId, cancellationToken).ConfigureAwait(false);
        }

        private async Task<long> ResolveSelfOrWardStudentIdAsync(long? requestedStudentId, CancellationToken cancellationToken)
        {
            if (_currentUser!.IsInRole(SecurityConstants.STUDENT))
            {
                if (!_currentUser.StudentId.HasValue)
                {
                    throw new UnauthorizedAccessException("Student context missing.");
                }
                if (requestedStudentId.HasValue && requestedStudentId.Value != _currentUser.StudentId.Value)
                {
                    throw new UnauthorizedAccessException("Students may only access their own SIS record.");
                }
                return _currentUser.StudentId.Value;
            }

            var wardIds = new HashSet<long>(_currentUser.WardStudentIds);
            if (_currentUser.UserId.HasValue)
            {
                var dbWards = await _repository.ListParentWardsAsync(_currentUser.UserId.Value, null, cancellationToken).ConfigureAwait(false);
                foreach (var w in dbWards)
                {
                    wardIds.Add(w.StudentId);
                }
            }

            if (wardIds.Count == 0)
            {
                throw new UnauthorizedAccessException("Parent ward mapping not found.");
            }

            if (requestedStudentId.HasValue && !wardIds.Contains(requestedStudentId.Value))
            {
                throw new UnauthorizedAccessException("Parents may only access linked ward SIS records.");
            }

            return requestedStudentId ?? wardIds.First();
        }

        private async Task<string> ResolveInstitutionNameAsync(CancellationToken cancellationToken)
        {
            if (_masterDataRepository == null)
            {
                return "Vidyasagar Institute of Technology and Management";
            }

            var profile = await _masterDataRepository.GetInstitutionProfileAsync(cancellationToken).ConfigureAwait(false);
            return !string.IsNullOrWhiteSpace(profile?.InstitutionName)
                ? profile.InstitutionName
                : "Vidyasagar Institute of Technology and Management";
        }

        private async Task TryAuditAsync(string action, string entityName, long entityId, object payload, CancellationToken cancellationToken)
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
    }
}
