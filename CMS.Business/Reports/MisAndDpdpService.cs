// Author: Anushka
// Date: 2026-12-03
// Purpose: MIS Dashboard, NAAC regulatory PDF/Excel export, and DPDP Act compliance service (FR-RPT-01..03, NFR-05).

using System.Globalization;
using System.Text.Json;
using CMS.Business.Common;
using CMS.DataAccess.MasterData;
using CMS.DataAccess.Reports;
using CMS.Models.Common;
using CMS.Models.Reports;

namespace CMS.Business.Reports
{
    public interface IMisAndDpdpService
    {
        Task<ExecutiveKpiSummaryDto> GetKpiSummaryAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<NaacProgramProfileDto>> GetNaacProfileAsync(CancellationToken cancellationToken = default);
        Task<byte[]> ExportNaacExcelAsync(CancellationToken cancellationToken = default);
        Task<byte[]> ExportNaacPdfAsync(CancellationToken cancellationToken = default);
        Task<IReadOnlyList<DpdpConsentRecordDto>> ListConsentsAsync(long? studentId = null, CancellationToken cancellationToken = default);
        Task<long> RecordConsentAsync(RecordDpdpConsentRequest request, CancellationToken cancellationToken = default);
        Task<IReadOnlyList<DpdpErasureRequestDto>> ListErasuresAsync(CancellationToken cancellationToken = default);
        Task<long> ExecuteDpdpErasureAsync(ExecuteDpdpErasureRequest request, CancellationToken cancellationToken = default);
    }

    public sealed class MisAndDpdpService : IMisAndDpdpService
    {
        private readonly IMisAndDpdpRepository _repository;
        private readonly IPdfDocumentRenderer _pdfRenderer;
        private readonly IExcelExporter _excelExporter;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;
        private readonly IMasterDataRepository? _masterDataRepository;

        public MisAndDpdpService(
            IMisAndDpdpRepository repository,
            IPdfDocumentRenderer pdfRenderer,
            IExcelExporter excelExporter,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null,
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
            _masterDataRepository = masterDataRepository;
        }

        public Task<ExecutiveKpiSummaryDto> GetKpiSummaryAsync(CancellationToken cancellationToken = default)
        {
            EnsureReportsAccess();
            return _repository.GetKpiSummaryAsync(cancellationToken);
        }

        public Task<IReadOnlyList<NaacProgramProfileDto>> GetNaacProfileAsync(CancellationToken cancellationToken = default)
        {
            EnsureReportsAccess();
            return _repository.GetNaacProgramProfileAsync(cancellationToken);
        }

        public async Task<byte[]> ExportNaacExcelAsync(CancellationToken cancellationToken = default)
        {
            var rows = await GetNaacProfileAsync(cancellationToken).ConfigureAwait(false);
            return _excelExporter.Export(new ExcelExportRequest
            {
                SheetName = "NAAC_AICTE_Summary",
                Title = "NAAC / AICTE Program Enrollment and Faculty Matrix",
                Headers = new[] { "ProgramCode", "ProgramName", "Level", "Dept", "EnrolledStudents", "FacultyCount", "AdmittedCount" },
                Rows = rows.Select(r => (IReadOnlyList<object?>)new object?[]
                {
                    r.ProgramCode, r.ProgramName, r.DegreeLevel, r.DepartmentCode, r.EnrolledStudents, r.DepartmentFaculty, r.AdmissionsConverted
                }).ToList()
            });
        }

        public async Task<byte[]> ExportNaacPdfAsync(CancellationToken cancellationToken = default)
        {
            var kpi = await GetKpiSummaryAsync(cancellationToken).ConfigureAwait(false);
            var rows = await GetNaacProfileAsync(cancellationToken).ConfigureAwait(false);
            var institutionName = await ResolveInstitutionNameAsync(cancellationToken).ConfigureAwait(false);
            return _pdfRenderer.RenderDocument(new PdfDocumentRequest
            {
                Title = "NAAC / AICTE Executive Summary Report",
                Subtitle = $"Generated on {DateTime.UtcNow:dd-MMM-yyyy}",
                InstitutionName = institutionName,
                GeneratedBy = _currentUser?.Username ?? "IQAC / Registrar Office",
                BodyParagraphs = new[]
                {
                    $"Active Students: {kpi.ActiveStudents} | Active Faculty: {kpi.ActiveFaculty} | Fee Collected: INR {kpi.TotalFeeCollectedInr:N2} | Fee Outstanding: INR {kpi.TotalFeeOutstandingInr:N2}"
                },
                Columns = new[] { "Code", "Program", "Level", "Dept", "Students", "Faculty", "Admitted" },
                Rows = rows.Select(r => (IReadOnlyList<string>)new[]
                {
                    r.ProgramCode, r.ProgramName, r.DegreeLevel, r.DepartmentCode,
                    r.EnrolledStudents.ToString(CultureInfo.InvariantCulture),
                    r.DepartmentFaculty.ToString(CultureInfo.InvariantCulture),
                    r.AdmissionsConverted.ToString(CultureInfo.InvariantCulture)
                }).ToList(),
                FooterNote = "Regulatory compliance snapshot under CMS MIS."
            });
        }

        public Task<IReadOnlyList<DpdpConsentRecordDto>> ListConsentsAsync(long? studentId = null, CancellationToken cancellationToken = default)
        {
            EnsureReportsAccess();
            return _repository.ListConsentsAsync(studentId, cancellationToken);
        }

        public async Task<long> RecordConsentAsync(RecordDpdpConsentRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureReportsAccess();
            var id = await _repository.RecordConsentAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("DPDP_CONSENT", "audit.DpdpConsentRecords", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<DpdpErasureRequestDto>> ListErasuresAsync(CancellationToken cancellationToken = default)
        {
            EnsureDpdpAdmin();
            return _repository.ListErasuresAsync(cancellationToken);
        }

        public async Task<long> ExecuteDpdpErasureAsync(ExecuteDpdpErasureRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureDpdpAdmin();
            var reqId = await _repository.ProcessErasureAsync(request, _currentUser?.UserId ?? 0, cancellationToken).ConfigureAwait(false);
            if (reqId <= 0)
            {
                throw new KeyNotFoundException($"Student {request.StudentId} was not found for DPDP erasure.");
            }
            await TryAuditAsync("DPDP_ERASURE_COMPLETED", "audit.DpdpErasureRequests", reqId, new { request.StudentId, request.Reason }, cancellationToken).ConfigureAwait(false);
            return reqId;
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

        private void EnsureReportsAccess()
        {
            if (_currentUser == null) return;
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required for MIS reports.");
            }
            if (!_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.HOD, SecurityConstants.EXAM_CONTROLLER, SecurityConstants.ACCOUNTANT))
            {
                throw new UnauthorizedAccessException("Staff role is required for MIS reports.");
            }
        }

        private void EnsureDpdpAdmin()
        {
            if (_currentUser == null) return;
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required for DPDP erasure.");
            }
            if (!_currentUser.HasAnyRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR))
            {
                throw new UnauthorizedAccessException("Super Admin, Principal, or Registrar authority required for DPDP erasure.");
            }
        }

        private async Task TryAuditAsync(string action, string entityName, long entityId, object payload, CancellationToken cancellationToken)
        {
            if (_auditService == null) return;
            await _auditService.WriteAsync(new AuditLogWriteRequest
            {
                UserId = _currentUser?.UserId,
                Action = action,
                EntityName = entityName,
                EntityId = entityId.ToString(CultureInfo.InvariantCulture),
                NewValuesJson = JsonSerializer.Serialize(payload),
                IpAddress = _currentUser?.IpAddress,
                CorrelationId = _currentUser?.CorrelationId
            }, cancellationToken).ConfigureAwait(false);
        }
    }
}
