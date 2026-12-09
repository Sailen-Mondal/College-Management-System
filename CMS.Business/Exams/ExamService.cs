// Author: Anushka
// Date: 2026-12-03
// Purpose: Exams & Results business logic enforcing 3-tier Hall Ticket gate, marks lock, moderation audit, ClosedXML import, CBCS SGPA/CGPA, and analytics.

using System.Globalization;
using System.Text.Json;
using ClosedXML.Excel;
using CMS.Business.Attendance;
using CMS.Models.Attendance;
using CMS.Business.Common;
using CMS.DataAccess.Exams;
using CMS.DataAccess.Faculty;
using CMS.DataAccess.MasterData;
using CMS.DataAccess.Students;
using CMS.Models.Common;
using CMS.Models.Exams;
using CMS.Models.MasterData;

namespace CMS.Business.Exams
{
    public sealed class ExamService : IExamService
    {
        private readonly IExamRepository _repository;
        private readonly IMasterDataRepository _masterDataRepository;
        private readonly IStudentRepository _studentRepository;
        private readonly IAttendanceEligibilityReader _attendanceReader;
        private readonly IFeeDuesGateway _feeDuesGateway;
        private readonly IPdfDocumentRenderer _pdfRenderer;
        private readonly ICurrentUserContext? _currentUser;
        private readonly IAuditService? _auditService;
        private readonly INotificationDispatcher? _notificationDispatcher;
        private readonly IFacultyRepository? _facultyRepository;

        public ExamService(
            IExamRepository repository,
            IMasterDataRepository masterDataRepository,
            IStudentRepository studentRepository,
            IAttendanceEligibilityReader attendanceReader,
            IFeeDuesGateway feeDuesGateway,
            IPdfDocumentRenderer pdfRenderer,
            ICurrentUserContext? currentUser = null,
            IAuditService? auditService = null,
            INotificationDispatcher? notificationDispatcher = null,
            IFacultyRepository? facultyRepository = null)
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentNullException.ThrowIfNull(masterDataRepository);
            ArgumentNullException.ThrowIfNull(studentRepository);
            ArgumentNullException.ThrowIfNull(attendanceReader);
            ArgumentNullException.ThrowIfNull(feeDuesGateway);
            ArgumentNullException.ThrowIfNull(pdfRenderer);

            _repository = repository;
            _masterDataRepository = masterDataRepository;
            _studentRepository = studentRepository;
            _attendanceReader = attendanceReader;
            _feeDuesGateway = feeDuesGateway;
            _pdfRenderer = pdfRenderer;
            _currentUser = currentUser;
            _auditService = auditService;
            _notificationDispatcher = notificationDispatcher;
            _facultyRepository = facultyRepository;
        }

        public Task<IReadOnlyList<ExamTypeDto>> ListTypesAsync(CancellationToken cancellationToken = default)
            => _repository.ListTypesAsync(cancellationToken);

        public async Task<long> UpsertTypeAsync(UpsertExamTypeRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureExamControllerOrAdmin();
            var id = await _repository.UpsertTypeAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT_EXAM_TYPE", "exam.ExamTypes", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<ExamCycleDto>> ListCyclesAsync(long? academicYearId = null, CancellationToken cancellationToken = default)
            => _repository.ListCyclesAsync(academicYearId, cancellationToken);

        public async Task<long> UpsertCycleAsync(UpsertExamCycleRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureExamControllerOrAdmin();
            var id = await _repository.UpsertCycleAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("UPSERT_EXAM_CYCLE", "exam.ExamCycles", id, request, cancellationToken).ConfigureAwait(false);
            return id;
        }

        public Task<IReadOnlyList<ExamDateSheetItemDto>> ListDateSheetAsync(long? examCycleId = null, CancellationToken cancellationToken = default)
            => _repository.ListDateSheetAsync(examCycleId, cancellationToken);

        public async Task<UpsertDateSheetResultDto> UpsertDateSheetAsync(UpsertExamDateSheetRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureExamControllerOrAdmin();
            var res = await _repository.UpsertDateSheetAsync(request, cancellationToken).ConfigureAwait(false);
            if (res.ResultCode != 0)
            {
                throw new InvalidOperationException(res.ResultMessage);
            }
            await TryAuditAsync("UPSERT_DATESHEET", "exam.ExamDateSheets", res.DateSheetId ?? 0, request, cancellationToken).ConfigureAwait(false);
            return res;
        }

        public async Task<IReadOnlyList<HallTicketDto>> ListHallTicketsAsync(long? examCycleId = null, long? studentId = null, CancellationToken cancellationToken = default)
        {
            studentId = EnforceStudentOrWardReadScope(studentId);
            var tickets = await _repository.ListHallTicketsAsync(examCycleId, studentId, cancellationToken).ConfigureAwait(false);
            if (tickets.Count == 0)
            {
                return tickets;
            }

            var cycles = await _repository.ListCyclesAsync(null, cancellationToken).ConfigureAwait(false);
            var cycleMap = cycles.ToDictionary(c => c.ExamCycleId);
            var attCache = new Dictionary<(long AcademicYearId, int SemesterNumber), Dictionary<long, ExamAttendanceEligibilityDto>>();

            foreach (var ht in tickets)
            {
                if (!cycleMap.TryGetValue(ht.ExamCycleId, out var cycle))
                {
                    continue;
                }

                var key = (cycle.AcademicYearId, cycle.SemesterNumber);
                if (!attCache.TryGetValue(key, out var attByStudent))
                {
                    var attList = await _attendanceReader.GetExamEligibilitySummaryAsync(
                        cycle.AcademicYearId,
                        cycle.SemesterNumber,
                        null,
                        studentId,
                        cancellationToken).ConfigureAwait(false);
                    attByStudent = attList.ToDictionary(a => a.StudentId);
                    attCache[key] = attByStudent;
                }

                if (attByStudent.TryGetValue(ht.StudentId, out var attSummary))
                {
                    ht.AttendancePercent = attSummary.OverallPercent;
                    ht.AttendanceStatus = attSummary.EligibilityStatus;
                }

                var feeStatus = await _feeDuesGateway.CheckStudentEligibilityAsync(ht.StudentId, cycle.AcademicYearId, cancellationToken).ConfigureAwait(false);
                ht.IsFeeCleared = feeStatus.IsCleared;

                if (!ht.IsPrincipalOverride)
                {
                    var attOk = string.Equals(ht.AttendanceStatus, "Eligible", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(ht.AttendanceStatus, "CondonationApproved", StringComparison.OrdinalIgnoreCase);
                    ht.EligibilityStatus = (attOk, ht.IsFeeCleared) switch
                    {
                        (true, true) => "Issued",
                        (false, false) => "BlockedBoth",
                        (false, true) => "BlockedAttendance",
                        (true, false) => "BlockedFees"
                    };
                }
            }

            return tickets;
        }

        public async Task<HallTicketDto> EvaluateAndIssueHallTicketAsync(EvaluateHallTicketRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureExamControllerOrAdmin();

            var cycles = await _repository.ListCyclesAsync(null, cancellationToken).ConfigureAwait(false);
            var cycle = cycles.FirstOrDefault(c => c.ExamCycleId == request.ExamCycleId)
                ?? throw new KeyNotFoundException($"Exam cycle {request.ExamCycleId} was not found.");

            var student = await _studentRepository.GetStudentByIdAsync(request.StudentId, null, cancellationToken).ConfigureAwait(false)
                ?? throw new KeyNotFoundException($"Student {request.StudentId} was not found.");

            var attList = await _attendanceReader.GetExamEligibilitySummaryAsync(cycle.AcademicYearId, cycle.SemesterNumber, null, request.StudentId, cancellationToken).ConfigureAwait(false);
            var attSummary = attList.FirstOrDefault();
            var attPercent = attSummary?.OverallPercent ?? 100.00m;
            var attStatus = attSummary?.EligibilityStatus ?? "Eligible";
            var attOk = string.Equals(attStatus, "Eligible", StringComparison.OrdinalIgnoreCase)
                || string.Equals(attStatus, "CondonationApproved", StringComparison.OrdinalIgnoreCase);

            var feeStatus = await _feeDuesGateway.CheckStudentEligibilityAsync(request.StudentId, cycle.AcademicYearId, cancellationToken).ConfigureAwait(false);
            var feeOk = feeStatus.IsCleared;

            var overrideApplied = request.IsPrincipalOverride && !string.IsNullOrWhiteSpace(request.OverrideReason);
            if (overrideApplied && _currentUser != null && _currentUser.IsAuthenticated
                && !_currentUser.HasAnyRole(SecurityConstants.PRINCIPAL, SecurityConstants.SUPER_ADMIN, SecurityConstants.REGISTRAR))
            {
                throw new UnauthorizedAccessException("Principal, Registrar, or Super Admin approval is required for Hall Ticket override.");
            }

            string eligibility;
            if (overrideApplied || (attOk && feeOk))
            {
                eligibility = "Issued";
            }
            else if (!attOk && !feeOk)
            {
                eligibility = "BlockedBoth";
            }
            else if (!attOk)
            {
                eligibility = "BlockedAttendance";
            }
            else
            {
                eligibility = "BlockedFees";
            }

            await _repository.SaveHallTicketAsync(
                cycle.ExamCycleId,
                student.StudentId,
                student.EnrolmentNo,
                student.FullName,
                attPercent,
                attStatus,
                feeOk,
                overrideApplied,
                request.OverrideReason,
                eligibility,
                cancellationToken).ConfigureAwait(false);

            await TryAuditAsync("EVALUATE_HALL_TICKET", "exam.HallTickets", student.StudentId, new { cycle.ExamCycleId, eligibility, attPercent, feeOk, overrideApplied }, cancellationToken).ConfigureAwait(false);

            var tickets = await _repository.ListHallTicketsAsync(cycle.ExamCycleId, student.StudentId, cancellationToken).ConfigureAwait(false);
            return tickets.First();
        }

        public async Task<byte[]> RenderHallTicketPdfAsync(long examCycleId, long studentId, CancellationToken cancellationToken = default)
        {
            studentId = EnforceStudentOrWardReadScope(studentId) ?? studentId;
            var tickets = await _repository.ListHallTicketsAsync(examCycleId, studentId, cancellationToken).ConfigureAwait(false);
            var ht = tickets.FirstOrDefault() ?? throw new KeyNotFoundException("Hall ticket not evaluated for this student.");

            if (!string.Equals(ht.EligibilityStatus, "Issued", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Hall ticket is withheld ({ht.EligibilityStatus}).");
            }

            if (!ht.IsPrincipalOverride)
            {
                var cycles = await _repository.ListCyclesAsync(null, cancellationToken).ConfigureAwait(false);
                var cycle = cycles.FirstOrDefault(c => c.ExamCycleId == examCycleId);
                if (cycle != null)
                {
                    var attList = await _attendanceReader.GetExamEligibilitySummaryAsync(cycle.AcademicYearId, cycle.SemesterNumber, null, studentId, cancellationToken).ConfigureAwait(false);
                    var attSummary = attList.FirstOrDefault();
                    if (attSummary != null
                        && !string.Equals(attSummary.EligibilityStatus, "Eligible", StringComparison.OrdinalIgnoreCase)
                        && !string.Equals(attSummary.EligibilityStatus, "CondonationApproved", StringComparison.OrdinalIgnoreCase))
                    {
                        throw new InvalidOperationException($"Hall ticket is withheld due to attendance ({attSummary.EligibilityStatus}).");
                    }

                    var feeEligibility = await _feeDuesGateway.CheckStudentEligibilityAsync(studentId, cycle.AcademicYearId, cancellationToken).ConfigureAwait(false);
                    if (feeEligibility != null && !feeEligibility.IsCleared)
                    {
                        throw new InvalidOperationException($"Hall ticket is withheld due to unpaid fee dues (INR {feeEligibility.OutstandingAmountInr:N2}).");
                    }
                }
            }

            var sheet = await _repository.ListDateSheetAsync(examCycleId, cancellationToken).ConfigureAwait(false);
            var institutionName = await ResolveInstitutionNameAsync(cancellationToken).ConfigureAwait(false);

            return _pdfRenderer.RenderDocument(new PdfDocumentRequest
            {
                Title = "Examination Hall Ticket",
                Subtitle = $"{ht.CycleName} | Hall Ticket No: {ht.HallTicketNo}",
                InstitutionName = institutionName,
                GeneratedBy = _currentUser?.Username ?? "Controller of Examinations",
                BodyParagraphs = new[]
                {
                    $"Candidate: {ht.StudentName} ({ht.EnrolmentNo}) | Attendance: {ht.AttendancePercent:N2}% ({ht.AttendanceStatus}) | Fee Status: {(ht.IsFeeCleared ? "Cleared" : "Override Approved")}"
                },
                Columns = new[] { "Date", "Slot", "Course", "Subject", "Room" },
                Rows = sheet.Select(d => (IReadOnlyList<string>)new[]
                {
                    d.ExamDate.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture), d.SessionSlot, d.CourseCode, d.CourseTitle, d.RoomCode
                }).ToList(),
                FooterNote = "Carry printed Hall Ticket and valid College Photo ID Card to the exam hall."
            });
        }

        public Task<IReadOnlyList<ExamMarkDto>> ListMarksAsync(long? examCycleId = null, long? examTypeId = null, long? courseId = null, CancellationToken cancellationToken = default)
        {
            EnsureMarksMarkerOrController();
            return _repository.ListMarksAsync(examCycleId, examTypeId, courseId, null, cancellationToken);
        }

        public async Task<long> SaveMarkAsync(SaveExamMarkRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureMarksMarkerOrController();
            await EnsureFacultyOwnsCourseAsync(request.CourseId, cancellationToken).ConfigureAwait(false);
            var (code, msg, markId) = await _repository.UpsertMarkAsync(request, _currentUser?.FacultyId, cancellationToken).ConfigureAwait(false);
            if (code != 0)
            {
                throw new InvalidOperationException(msg);
            }
            return markId ?? 0;
        }

        public async Task<int> ImportMarksExcelAsync(long examCycleId, long examTypeId, long courseId, Stream excelStream, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(excelStream);
            EnsureMarksMarkerOrController();
            await EnsureFacultyOwnsCourseAsync(courseId, cancellationToken).ConfigureAwait(false);

            var students = (await _studentRepository.ListStudentsAsync(cancellationToken: cancellationToken).ConfigureAwait(false))
                .ToDictionary(s => s.EnrolmentNo, StringComparer.OrdinalIgnoreCase);

            using var wb = new XLWorkbook(excelStream);
            var ws = wb.Worksheets.First();
            var imported = 0;

            foreach (var row in ws.RowsUsed().Skip(1))
            {
                var enrol = row.Cell(1).GetString().Trim();
                if (string.IsNullOrWhiteSpace(enrol) || !students.TryGetValue(enrol, out var student))
                {
                    continue;
                }

                var marks = row.Cell(2).TryGetValue<decimal>(out var val) ? val : 0m;
                var absentText = row.Cell(3).GetString().Trim();
                var isAbsent = absentText.Equals("Y", StringComparison.OrdinalIgnoreCase) || absentText.Equals("true", StringComparison.OrdinalIgnoreCase);

                var (code, msg, _) = await _repository.UpsertMarkAsync(new SaveExamMarkRequest
                {
                    ExamCycleId = examCycleId,
                    ExamTypeId = examTypeId,
                    CourseId = courseId,
                    StudentId = student.StudentId,
                    EnrolmentNo = student.EnrolmentNo,
                    StudentName = student.FullName,
                    MarksObtained = marks,
                    IsAbsent = isAbsent,
                    IsUfmHold = false
                }, _currentUser?.FacultyId, cancellationToken).ConfigureAwait(false);

                if (code != 0)
                {
                    throw new InvalidOperationException($"Row {enrol}: {msg}");
                }
                imported++;
            }

            await TryAuditAsync("IMPORT_MARKS_EXCEL", "exam.ExamMarks", courseId, new { examCycleId, examTypeId, Imported = imported }, cancellationToken).ConfigureAwait(false);
            return imported;
        }

        public async Task<int> LockMarksAsync(LockExamMarksRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureMarksMarkerOrController();
            await EnsureFacultyOwnsCourseAsync(request.CourseId, cancellationToken).ConfigureAwait(false);
            var locked = await _repository.LockMarksAsync(request, cancellationToken).ConfigureAwait(false);
            await TryAuditAsync("LOCK_MARKS", "exam.ExamMarks", request.CourseId, new { request.ExamCycleId, request.ExamTypeId, Locked = locked }, cancellationToken).ConfigureAwait(false);
            return locked;
        }

        public async Task<int> ModerateMarkAsync(long markId, ModerateMarkRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);
            EnsureExamControllerOrAdmin();
            var rows = await _repository.ModerateMarkAsync(markId, request.RevisedMarks, request.ModerationType, request.Reason, _currentUser?.UserId ?? 0, cancellationToken).ConfigureAwait(false);
            if (rows <= 0)
            {
                throw new InvalidOperationException("Mark record not found or revised marks exceed MaxMarks.");
            }
            await TryAuditAsync("MODERATE_MARK", "exam.MarkModerations", markId, request, cancellationToken).ConfigureAwait(false);
            return rows;
        }

        public async Task<int> ProcessCycleResultsAsync(long examCycleId, CancellationToken cancellationToken = default)
        {
            EnsureExamControllerOrAdmin();

            var cycles = await _repository.ListCyclesAsync(null, cancellationToken).ConfigureAwait(false);
            var cycle = cycles.FirstOrDefault(c => c.ExamCycleId == examCycleId)
                ?? throw new KeyNotFoundException($"Exam cycle {examCycleId} was not found.");

            var marks = await _repository.ListMarksAsync(examCycleId, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (marks.Count == 0)
            {
                return 0;
            }

            var scheme = await _masterDataRepository.ListGradingSchemeByRegulationAsync(cycle.RegulationId, cancellationToken).ConfigureAwait(false);
            var byStudent = marks.GroupBy(m => m.StudentId);
            var processed = 0;

            foreach (var sg in byStudent)
            {
                var first = sg.First();
                var courseResults = new List<StudentCourseResultDto>();
                decimal totalRegCredits = 0m;
                decimal totalEarnedCredits = 0m;
                decimal weightedPoints = 0m;
                var backlogs = 0;
                var anyUfm = false;

                foreach (var cg in sg.GroupBy(x => x.CourseId))
                {
                    var sample = cg.First();
                    var totalWeight = cg.Sum(x => x.WeightagePercent);
                    decimal score100 = 0m;

                    if (totalWeight > 0)
                    {
                        score100 = cg.Sum(x =>
                        {
                            if (x.IsAbsent || x.MaxMarks <= 0)
                            {
                                return 0m;
                            }
                            return (x.MarksObtained / x.MaxMarks) * x.WeightagePercent;
                        }) * (100.0m / totalWeight);
                    }

                    score100 = Math.Round(score100, 2);
                    var courseUfm = cg.Any(x => x.IsUfmHold);
                    var courseAbsent = cg.All(x => x.IsAbsent);
                    if (courseUfm)
                    {
                        anyUfm = true;
                    }

                    var (grade, gp, pass) = ResolveCbcsGrade(score100, courseAbsent || courseUfm, scheme);
                    totalRegCredits += sample.Credits;
                    if (pass)
                    {
                        totalEarnedCredits += sample.Credits;
                    }
                    else
                    {
                        backlogs++;
                    }
                    weightedPoints += sample.Credits * gp;

                    courseResults.Add(new StudentCourseResultDto
                    {
                        ExamCycleId = examCycleId,
                        StudentId = sg.Key,
                        CourseId = sample.CourseId,
                        CourseCode = sample.CourseCode,
                        CourseTitle = sample.CourseTitle,
                        Credits = sample.Credits,
                        TotalWeightedMarks = score100,
                        GradeLetter = courseUfm ? "UFM" : (courseAbsent ? "AB" : grade),
                        GradePoint = gp,
                        IsPass = pass,
                        IsBacklog = !pass,
                        IsUfmHold = courseUfm
                    });
                }

                var sgpa = totalRegCredits > 0 ? Math.Round(weightedPoints / totalRegCredits, 2) : 0m;
                var cgpa = sgpa;
                var priorResults = await _repository.ListSemesterResultsAsync(null, sg.Key, false, cancellationToken).ConfigureAwait(false);
                if (priorResults != null && priorResults.Count > 0)
                {
                    var distinctPriors = priorResults
                        .Where(r => r.ExamCycleId != examCycleId && r.SemesterNumber != cycle.SemesterNumber && r.TotalCreditsRegistered > 0)
                        .GroupBy(r => r.SemesterNumber)
                        .Select(g => g.OrderByDescending(x => x.ExamCycleId).First())
                        .ToList();
                    if (distinctPriors.Count > 0)
                    {
                        var cumulativeCredits = totalRegCredits + distinctPriors.Sum(r => r.TotalCreditsRegistered);
                        var cumulativePoints = (totalRegCredits * sgpa) + distinctPriors.Sum(r => r.TotalCreditsRegistered * r.Sgpa);
                        if (cumulativeCredits > 0)
                        {
                            cgpa = Math.Round(cumulativePoints / cumulativeCredits, 2);
                        }
                    }
                }
                var status = anyUfm ? "Withheld" : (backlogs > 0 ? "Backlog" : "Pass");

                var semResult = new StudentSemesterResultDto
                {
                    ExamCycleId = examCycleId,
                    AcademicYearId = cycle.AcademicYearId,
                    SemesterNumber = cycle.SemesterNumber,
                    StudentId = sg.Key,
                    EnrolmentNo = first.EnrolmentNo,
                    StudentName = first.StudentName,
                    TotalCreditsRegistered = totalRegCredits,
                    TotalCreditsEarned = totalEarnedCredits,
                    Sgpa = sgpa,
                    Cgpa = cgpa,
                    BacklogCount = backlogs,
                    ResultStatus = status
                };

                foreach (var cr in courseResults)
                {
                    await _repository.SaveCourseAndSemesterResultAsync(semResult, cr, cancellationToken).ConfigureAwait(false);
                }
                processed++;
            }

            await TryAuditAsync("PROCESS_RESULTS", "exam.StudentSemesterResults", examCycleId, new { ProcessedStudents = processed }, cancellationToken).ConfigureAwait(false);
            return processed;
        }

        public async Task<int> PublishCycleResultsAsync(long examCycleId, CancellationToken cancellationToken = default)
        {
            EnsureExamControllerOrAdmin();
            var count = await _repository.PublishCycleResultsAsync(examCycleId, cancellationToken).ConfigureAwait(false);

            if (count > 0 && _notificationDispatcher != null)
            {
                var results = await _repository.ListSemesterResultsAsync(examCycleId, null, true, cancellationToken).ConfigureAwait(false);
                foreach (var r in results)
                {
                    var student = await _studentRepository.GetStudentByIdAsync(r.StudentId, null, cancellationToken).ConfigureAwait(false);
                    if (student != null && !string.IsNullOrWhiteSpace(student.Email))
                    {
                        await _notificationDispatcher.EnqueueAsync(
                            new NotificationDispatchRequest
                            {
                                JobType = "EXM_RESULT_PUBLISHED",
                                Channel = "EMAIL",
                                Recipient = student.Email,
                                Subject = $"Semester {r.SemesterNumber} Results Published ({r.CycleCode})",
                                PayloadJson = JsonSerializer.Serialize(new
                                {
                                    Body = $"Dear {r.StudentName}, your Semester {r.SemesterNumber} results for {r.CycleCode} are published. Enrolment: {r.EnrolmentNo}, SGPA: {r.Sgpa:N2}, Status: {r.ResultStatus}.",
                                    r.EnrolmentNo,
                                    r.Sgpa,
                                    r.ResultStatus
                                }),
                                CorrelationId = _currentUser?.CorrelationId
                            },
                            cancellationToken).ConfigureAwait(false);
                    }
                }
            }

            await TryAuditAsync("PUBLISH_RESULTS", "exam.ExamCycles", examCycleId, new { PublishedStudents = count }, cancellationToken).ConfigureAwait(false);
            return count;
        }

        public Task<IReadOnlyList<StudentSemesterResultDto>> ListResultsAsync(long? examCycleId = null, long? studentId = null, CancellationToken cancellationToken = default)
        {
            var isStudentOrParent = _currentUser != null
                && _currentUser.IsAuthenticated
                && _currentUser.HasAnyRole(SecurityConstants.STUDENT, SecurityConstants.PARENT)
                && !_currentUser.HasAnyRole(SecurityConstants.EXAM_CONTROLLER, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR);

            studentId = EnforceStudentOrWardReadScope(studentId);
            return _repository.ListSemesterResultsAsync(examCycleId, studentId, isStudentOrParent, cancellationToken);
        }

        public async Task<byte[]> RenderGradeCardPdfAsync(long examCycleId, long studentId, CancellationToken cancellationToken = default)
        {
            var scopedId = EnforceStudentOrWardReadScope(studentId) ?? studentId;
            var isRestricted = _currentUser != null && _currentUser.IsAuthenticated
                && _currentUser.HasAnyRole(SecurityConstants.STUDENT, SecurityConstants.PARENT)
                && !_currentUser.HasAnyRole(SecurityConstants.EXAM_CONTROLLER, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR);

            var sems = await _repository.ListSemesterResultsAsync(examCycleId, scopedId, isRestricted, cancellationToken).ConfigureAwait(false);
            var sem = sems.FirstOrDefault() ?? throw new KeyNotFoundException("Published grade card was not found for this student.");
            var courses = await _repository.ListCourseResultsAsync(examCycleId, scopedId, cancellationToken).ConfigureAwait(false);
            var institutionName = await ResolveInstitutionNameAsync(cancellationToken).ConfigureAwait(false);

            return _pdfRenderer.RenderDocument(new PdfDocumentRequest
            {
                Title = "Statement of Grades / Mark Sheet",
                Subtitle = $"{sem.CycleName} | Enrolment: {sem.EnrolmentNo}",
                InstitutionName = institutionName,
                GeneratedBy = _currentUser?.Username ?? "Controller of Examinations",
                BodyParagraphs = new[]
                {
                    $"Student: {sem.StudentName} ({sem.EnrolmentNo}) | Semester {sem.SemesterNumber} | SGPA: {sem.Sgpa:N2} | CGPA: {sem.Cgpa:N2} | Result: {sem.ResultStatus} (Backlogs: {sem.BacklogCount})"
                },
                Columns = new[] { "Course Code", "Course Title", "Credits", "Weighted %", "Grade", "Points", "Status" },
                Rows = courses.Select(c => (IReadOnlyList<string>)new[]
                {
                    c.CourseCode,
                    c.CourseTitle,
                    c.Credits.ToString("0.0", CultureInfo.InvariantCulture),
                    c.TotalWeightedMarks.ToString("N2", CultureInfo.InvariantCulture),
                    c.GradeLetter,
                    c.GradePoint.ToString("0.00", CultureInfo.InvariantCulture),
                    c.IsUfmHold ? "UFM" : (c.IsPass ? "Pass" : "Backlog")
                }).ToList(),
                FooterNote = "Verified CBCS Grade Card issued by Controller of Examinations."
            });
        }

        public async Task<ExamAnalyticsDto> GetResultAnalyticsAsync(long examCycleId, CancellationToken cancellationToken = default)
        {
            EnsureExamControllerOrAdmin();
            var rows = await _repository.ListSemesterResultsAsync(examCycleId, null, false, cancellationToken).ConfigureAwait(false);
            var courseRows = await _repository.ListCourseResultsAsync(examCycleId, null, cancellationToken).ConfigureAwait(false);
            var passed = rows.Count(r => r.ResultStatus == "Pass");
            var topper = rows.OrderByDescending(r => r.Sgpa).FirstOrDefault();

            var subjectAnalytics = (courseRows ?? Array.Empty<StudentCourseResultDto>())
                .GroupBy(c => new { c.CourseId, c.CourseCode, c.CourseTitle })
                .Select(g =>
                {
                    var appeared = g.Count();
                    var subjPass = g.Count(x => x.IsPass);
                    return new SubjectPerformanceItemDto
                    {
                        CourseId = g.Key.CourseId,
                        CourseCode = g.Key.CourseCode,
                        CourseTitle = g.Key.CourseTitle,
                        AppearedCount = appeared,
                        PassedCount = subjPass,
                        BacklogCount = appeared - subjPass,
                        PassPercent = appeared > 0 ? Math.Round(subjPass * 100.0m / appeared, 2) : 0m,
                        AverageWeightedMarks = appeared > 0 ? Math.Round(g.Average(x => x.TotalWeightedMarks), 2) : 0m,
                        HighestWeightedMarks = appeared > 0 ? Math.Round(g.Max(x => x.TotalWeightedMarks), 2) : 0m
                    };
                })
                .OrderBy(s => s.CourseCode, StringComparer.OrdinalIgnoreCase)
                .ToList();

            return new ExamAnalyticsDto
            {
                ExamCycleId = examCycleId,
                TotalStudents = rows.Count,
                PassedStudents = passed,
                BacklogStudents = rows.Count(r => r.ResultStatus == "Backlog"),
                WithheldStudents = rows.Count(r => r.ResultStatus == "Withheld"),
                PassPercent = rows.Count > 0 ? Math.Round(passed * 100.0m / rows.Count, 2) : 0m,
                HighestSgpa = topper?.Sgpa ?? 0m,
                TopperName = topper?.StudentName,
                TopperEnrolmentNo = topper?.EnrolmentNo,
                SubjectAnalytics = subjectAnalytics
            };
        }

        private static (string Grade, decimal Point, bool Pass) ResolveCbcsGrade(decimal percent, bool forceFail, IReadOnlyList<GradingSchemeEntryDto> scheme)
        {
            if (forceFail)
            {
                return ("F", 0.00m, false);
            }

            if (scheme.Count > 0)
            {
                var band = scheme.FirstOrDefault(s => percent >= s.MinPercent && percent <= s.MaxPercent)
                    ?? scheme.OrderByDescending(s => s.MinPercent).FirstOrDefault(s => percent >= s.MinPercent);
                if (band != null)
                {
                    return (band.GradeLetter, band.GradePoint, band.IsPassGrade);
                }
            }

            if (percent >= 90m) return ("O", 10.00m, true);
            if (percent >= 80m) return ("A+", 9.00m, true);
            if (percent >= 70m) return ("A", 8.00m, true);
            if (percent >= 60m) return ("B+", 7.00m, true);
            if (percent >= 50m) return ("B", 6.00m, true);
            if (percent >= 40m) return ("P", 5.00m, true);
            return ("F", 0.00m, false);
        }

        private void EnsureExamControllerOrAdmin()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required.");
            }
            if (!_currentUser.HasAnyRole(SecurityConstants.EXAM_CONTROLLER, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR))
            {
                throw new UnauthorizedAccessException("Exam Controller or Admin role is required.");
            }
        }

        private async Task<string> ResolveInstitutionNameAsync(CancellationToken cancellationToken)
        {
            var profile = await _masterDataRepository.GetInstitutionProfileAsync(cancellationToken).ConfigureAwait(false);
            return !string.IsNullOrWhiteSpace(profile?.InstitutionName)
                ? profile.InstitutionName
                : "Vidyasagar Institute of Technology and Management";
        }

        private async Task EnsureFacultyOwnsCourseAsync(long courseId, CancellationToken cancellationToken)
        {
            if (_currentUser == null || !_currentUser.IsAuthenticated)
            {
                return;
            }

            if (_currentUser.HasAnyRole(
                SecurityConstants.EXAM_CONTROLLER,
                SecurityConstants.SUPER_ADMIN,
                SecurityConstants.PRINCIPAL,
                SecurityConstants.REGISTRAR,
                SecurityConstants.HOD))
            {
                return;
            }

            if (!_currentUser.IsInRole(SecurityConstants.FACULTY) || !_currentUser.FacultyId.HasValue)
            {
                throw new UnauthorizedAccessException("Faculty profile context is required to manage course marks.");
            }

            if (_facultyRepository == null)
            {
                return;
            }

            var allocations = await _facultyRepository
                .ListSubjectAllocationsAsync(facultyId: _currentUser.FacultyId.Value, activeOnly: true, cancellationToken: cancellationToken)
                .ConfigureAwait(false);
            if (!allocations.Any(a => a.CourseId == courseId))
            {
                throw new UnauthorizedAccessException("Faculty may only enter or lock marks for assigned courses.");
            }
        }

        private void EnsureMarksMarkerOrController()
        {
            if (_currentUser == null)
            {
                return;
            }
            if (!_currentUser.IsAuthenticated)
            {
                throw new UnauthorizedAccessException("Authentication is required.");
            }
            if (!_currentUser.HasAnyRole(SecurityConstants.FACULTY, SecurityConstants.HOD, SecurityConstants.EXAM_CONTROLLER, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR))
            {
                throw new UnauthorizedAccessException("Faculty, HOD, or Exam Controller role is required for marks operations.");
            }
        }

        private long? EnforceStudentOrWardReadScope(long? requestedStudentId)
        {
            if (_currentUser == null || !_currentUser.IsAuthenticated)
            {
                return requestedStudentId;
            }
            if (_currentUser.HasAnyRole(SecurityConstants.EXAM_CONTROLLER, SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR, SecurityConstants.HOD, SecurityConstants.FACULTY))
            {
                return requestedStudentId;
            }
            if (_currentUser.IsInRole(SecurityConstants.STUDENT))
            {
                if (!_currentUser.StudentId.HasValue)
                {
                    throw new UnauthorizedAccessException("Student context missing.");
                }
                if (requestedStudentId.HasValue && requestedStudentId.Value != _currentUser.StudentId.Value)
                {
                    throw new UnauthorizedAccessException("Students may only access their own exam records.");
                }
                return _currentUser.StudentId.Value;
            }
            if (_currentUser.IsInRole(SecurityConstants.PARENT))
            {
                if (_currentUser.WardStudentIds.Count == 0)
                {
                    throw new UnauthorizedAccessException("Parent ward mapping missing.");
                }
                if (requestedStudentId.HasValue && !_currentUser.WardStudentIds.Contains(requestedStudentId.Value))
                {
                    throw new UnauthorizedAccessException("Parents may only access linked ward exam records.");
                }
                return requestedStudentId ?? _currentUser.WardStudentIds[0];
            }
            throw new UnauthorizedAccessException("Authorized role required.");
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
