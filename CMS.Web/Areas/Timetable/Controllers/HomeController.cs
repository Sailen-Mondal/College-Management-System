// Author: Anushka
// Date: 2026-12-02
// Purpose: Thin BFF MVC 5 controller for Module 06 Timetable delegating all calls to CMS.Api.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using CMS.Models.Common;
using CMS.Models.Faculty;
using CMS.Models.MasterData;
using CMS.Models.Timetable;
using CMS.Web.Areas.Timetable.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.Timetable.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string TimetableApiPrefix = "api/v1/timetable";
        private const string MasterApiPrefix = "api/v1/master-data";
        private const string FacultyApiPrefix = "api/v1/faculty";

        [HttpGet]
        public async Task<ActionResult> Index(
            string tab = "grid",
            string viewType = "section",
            long? academicYearId = null,
            int? semesterNumber = null,
            long? sectionId = null,
            long? facultyId = null,
            long? roomId = null,
            string labBatch = null,
            long? checkSubEntryId = null,
            DateTime? checkSubDate = null)
        {
            string normalizedView = NormalizeViewType(viewType);
            TimetableWorkspaceViewModel model = new TimetableWorkspaceViewModel
            {
                ActiveTab = string.IsNullOrWhiteSpace(tab) ? "grid" : tab.Trim().ToLowerInvariant(),
                ViewType = normalizedView,
                SelectedAcademicYearId = academicYearId,
                SelectedSemesterNumber = semesterNumber,
                SelectedSectionId = sectionId,
                SelectedFacultyId = facultyId,
                SelectedRoomId = roomId,
                SelectedLabBatch = string.IsNullOrWhiteSpace(labBatch) ? string.Empty : labBatch.Trim().ToUpperInvariant(),
                CheckSubEntryId = checkSubEntryId,
                CheckSubDate = checkSubDate,
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            try
            {
                Task<List<AcademicYearDto>> yearsTask = GetApiAsync<List<AcademicYearDto>>(MasterApiPrefix + "/academic-years");
                Task<List<DepartmentDto>> deptsTask = GetApiAsync<List<DepartmentDto>>(MasterApiPrefix + "/departments?activeOnly=true");
                Task<List<CourseDto>> coursesTask = GetApiAsync<List<CourseDto>>(MasterApiPrefix + "/courses?activeOnly=true");
                Task<List<SectionDto>> sectionsTask = GetApiAsync<List<SectionDto>>(MasterApiPrefix + "/sections?activeOnly=true");
                Task<List<FacultyDirectoryItemDto>> facultyTask = GetApiAsync<List<FacultyDirectoryItemDto>>(FacultyApiPrefix + "/directory");
                Task<List<PeriodSlotDto>> slotsTask = GetApiAsync<List<PeriodSlotDto>>(BuildQuery(TimetableApiPrefix + "/periods", ("academicYearId", academicYearId), ("activeOnly", true)));
                Task<List<RoomDto>> roomsTask = GetApiAsync<List<RoomDto>>(TimetableApiPrefix + "/rooms?activeOnly=true");

                await Task.WhenAll(yearsTask, deptsTask, coursesTask, sectionsTask, facultyTask, slotsTask, roomsTask).ConfigureAwait(false);

                model.AcademicYears = yearsTask.Result ?? new List<AcademicYearDto>();
                model.Departments = deptsTask.Result ?? new List<DepartmentDto>();
                model.Courses = coursesTask.Result ?? new List<CourseDto>();
                model.Sections = sectionsTask.Result ?? new List<SectionDto>();
                model.FacultyDirectory = facultyTask.Result ?? new List<FacultyDirectoryItemDto>();
                model.PeriodSlots = slotsTask.Result ?? new List<PeriodSlotDto>();
                model.Rooms = roomsTask.Result ?? new List<RoomDto>();

                if (!model.SelectedAcademicYearId.HasValue && model.AcademicYears.Count > 0)
                {
                    AcademicYearDto defaultYear = model.AcademicYears.FirstOrDefault(y => y.IsCurrentDefault) ?? model.AcademicYears[0];
                    model.SelectedAcademicYearId = defaultYear.AcademicYearId;
                }

                bool isRestrictedFaculty = User.IsInRole(SecurityConstants.FACULTY)
                    && !User.IsInRole(SecurityConstants.SUPER_ADMIN)
                    && !User.IsInRole(SecurityConstants.PRINCIPAL)
                    && !User.IsInRole(SecurityConstants.REGISTRAR)
                    && !User.IsInRole(SecurityConstants.HOD)
                    && !User.IsInRole(SecurityConstants.EXAM_CONTROLLER);
                bool isHodOnly = User.IsInRole(SecurityConstants.HOD)
                    && !User.IsInRole(SecurityConstants.SUPER_ADMIN)
                    && !User.IsInRole(SecurityConstants.PRINCIPAL)
                    && !User.IsInRole(SecurityConstants.REGISTRAR);

                if (isRestrictedFaculty || isHodOnly)
                {
                    List<FacultyProfileDto> scopedProfiles = await TryGetApiAsync<List<FacultyProfileDto>>("api/v1/faculty/profiles?activeOnly=true").ConfigureAwait(false);
                    if (scopedProfiles != null && scopedProfiles.Count > 0)
                    {
                        model.FacultyDirectory = scopedProfiles
                            .Select(p => new FacultyDirectoryItemDto
                            {
                                FacultyId = p.FacultyId,
                                DepartmentId = p.DepartmentId,
                                DepartmentCode = p.DepartmentCode,
                                DepartmentName = p.DepartmentName,
                                EmployeeCode = p.EmployeeCode,
                                FullName = p.FullName,
                                Designation = p.Designation,
                                IsHod = p.IsHod,
                                OfficeRoom = p.OfficeRoom
                            })
                            .ToList();
                    }
                    else if (isRestrictedFaculty && model.FacultyDirectory.Count > 0)
                    {
                        string currentName = User.Identity != null ? User.Identity.Name ?? string.Empty : string.Empty;
                        FacultyDirectoryItemDto own = model.FacultyDirectory.FirstOrDefault(f =>
                            !string.IsNullOrWhiteSpace(f.FullName) && f.FullName.Equals(currentName, StringComparison.OrdinalIgnoreCase));
                        if (own != null)
                        {
                            model.FacultyDirectory = new List<FacultyDirectoryItemDto> { own };
                        }
                    }

                    if (isRestrictedFaculty && model.FacultyDirectory.Count > 0)
                    {
                        model.SelectedFacultyId = model.FacultyDirectory[0].FacultyId;
                    }
                }

                if (normalizedView == "section" && !model.SelectedSectionId.HasValue && model.Sections.Count > 0)
                {
                    model.SelectedSectionId = model.Sections[0].SectionId;
                }
                else if (normalizedView == "faculty" && !model.SelectedFacultyId.HasValue && model.FacultyDirectory.Count > 0)
                {
                    model.SelectedFacultyId = model.FacultyDirectory[0].FacultyId;
                }
                else if (normalizedView == "room" && !model.SelectedRoomId.HasValue && model.Rooms.Count > 0)
                {
                    model.SelectedRoomId = model.Rooms[0].RoomId;
                }

                long? filterSection = normalizedView == "section" ? model.SelectedSectionId : null;
                long? filterFaculty = normalizedView == "faculty" ? model.SelectedFacultyId : null;
                long? filterRoom = normalizedView == "room" ? model.SelectedRoomId : null;

                Task<List<TimetableEntryDto>> filteredEntriesTask = GetApiAsync<List<TimetableEntryDto>>(
                    BuildQuery(
                        TimetableApiPrefix + "/entries",
                        ("academicYearId", model.SelectedAcademicYearId),
                        ("semesterNumber", model.SelectedSemesterNumber),
                        ("sectionId", filterSection),
                        ("facultyId", filterFaculty),
                        ("roomId", filterRoom),
                        ("activeOnly", true)));

                Task<List<TimetableEntryDto>> allEntriesTask = TryGetApiAsync<List<TimetableEntryDto>>(
                    BuildQuery(
                        TimetableApiPrefix + "/entries",
                        ("academicYearId", model.SelectedAcademicYearId),
                        ("semesterNumber", model.SelectedSemesterNumber),
                        ("activeOnly", true)));

                Task<List<TimetableSubstituteDto>> subsTask = TryGetApiAsync<List<TimetableSubstituteDto>>(
                    BuildQuery(TimetableApiPrefix + "/substitutes", ("academicYearId", model.SelectedAcademicYearId)));

                Task<List<FacultyLeaveRequestDto>> leavesTask = TryGetApiAsync<List<FacultyLeaveRequestDto>>(
                    BuildQuery(FacultyApiPrefix + "/leaves", ("academicYearId", model.SelectedAcademicYearId), ("status", "Approved")));

                await Task.WhenAll(filteredEntriesTask, allEntriesTask, subsTask, leavesTask).ConfigureAwait(false);

                List<TimetableEntryDto> entries = filteredEntriesTask.Result ?? new List<TimetableEntryDto>();
                if (!string.IsNullOrWhiteSpace(model.SelectedLabBatch))
                {
                    entries = entries
                        .Where(e => string.Equals(e.LabBatchCode, "ALL", StringComparison.OrdinalIgnoreCase)
                                    || string.Equals(e.LabBatchCode, model.SelectedLabBatch, StringComparison.OrdinalIgnoreCase))
                        .ToList();
                }

                model.Entries = entries;
                model.AllEntries = allEntriesTask.Result ?? entries;
                model.Substitutes = subsTask.Result ?? new List<TimetableSubstituteDto>();
                model.ApprovedLeaves = leavesTask.Result ?? new List<FacultyLeaveRequestDto>();
                if (model.ActiveTab == "substitutes" && checkSubEntryId.HasValue && checkSubEntryId.Value > 0 && checkSubDate.HasValue)
                {
                    model.AvailableSubstitutes = await TryGetApiAsync<List<AvailableSubstituteDto>>(
                        BuildQuery(
                            TimetableApiPrefix + "/substitutes/available",
                            ("timetableEntryId", checkSubEntryId.Value),
                            ("substitutionDate", checkSubDate.Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))))
                        .ConfigureAwait(false) ?? new List<AvailableSubstituteDto>();
                }
                model.ViewScopeLabel = BuildViewScopeLabel(model);
                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                if (string.IsNullOrWhiteSpace(model.ErrorMessage))
                {
                    model.ErrorMessage = "CMS.Api is unavailable or requires sign-in: " + ex.Message;
                }
            }

            return View(model);
        }

        [HttpGet]
        public async Task<ActionResult> Print(
            string viewType = "section",
            long? targetId = null,
            long? academicYearId = null,
            int? semesterNumber = null)
        {
            string normalizedView = NormalizeViewType(viewType);
            TimetableWorkspaceViewModel model = new TimetableWorkspaceViewModel
            {
                ViewType = normalizedView,
                SelectedAcademicYearId = academicYearId,
                SelectedSemesterNumber = semesterNumber
            };

            try
            {
                Task<List<AcademicYearDto>> yearsTask = GetApiAsync<List<AcademicYearDto>>(MasterApiPrefix + "/academic-years");
                Task<List<SectionDto>> sectionsTask = GetApiAsync<List<SectionDto>>(MasterApiPrefix + "/sections?activeOnly=true");
                Task<List<FacultyDirectoryItemDto>> facultyTask = GetApiAsync<List<FacultyDirectoryItemDto>>(FacultyApiPrefix + "/directory");
                Task<List<PeriodSlotDto>> slotsTask = GetApiAsync<List<PeriodSlotDto>>(BuildQuery(TimetableApiPrefix + "/periods", ("academicYearId", academicYearId), ("activeOnly", true)));
                Task<List<RoomDto>> roomsTask = GetApiAsync<List<RoomDto>>(TimetableApiPrefix + "/rooms?activeOnly=true");

                await Task.WhenAll(yearsTask, sectionsTask, facultyTask, slotsTask, roomsTask).ConfigureAwait(false);

                model.AcademicYears = yearsTask.Result ?? new List<AcademicYearDto>();
                model.Sections = sectionsTask.Result ?? new List<SectionDto>();
                model.FacultyDirectory = facultyTask.Result ?? new List<FacultyDirectoryItemDto>();
                model.PeriodSlots = slotsTask.Result ?? new List<PeriodSlotDto>();
                model.Rooms = roomsTask.Result ?? new List<RoomDto>();

                long resolvedTargetId = targetId ?? 0;
                if (normalizedView == "section")
                {
                    if (resolvedTargetId <= 0 && model.Sections.Count > 0)
                    {
                        resolvedTargetId = model.Sections[0].SectionId;
                    }
                    model.SelectedSectionId = resolvedTargetId > 0 ? (long?)resolvedTargetId : null;
                }
                else if (normalizedView == "faculty")
                {
                    if (resolvedTargetId <= 0 && model.FacultyDirectory.Count > 0)
                    {
                        resolvedTargetId = model.FacultyDirectory[0].FacultyId;
                    }
                    model.SelectedFacultyId = resolvedTargetId > 0 ? (long?)resolvedTargetId : null;
                }
                else
                {
                    if (resolvedTargetId <= 0 && model.Rooms.Count > 0)
                    {
                        resolvedTargetId = model.Rooms[0].RoomId;
                    }
                    model.SelectedRoomId = resolvedTargetId > 0 ? (long?)resolvedTargetId : null;
                }

                if (resolvedTargetId > 0)
                {
                    string endpoint = normalizedView == "faculty"
                        ? $"{TimetableApiPrefix}/faculty/{resolvedTargetId}"
                        : normalizedView == "room"
                            ? $"{TimetableApiPrefix}/rooms/{resolvedTargetId}"
                            : $"{TimetableApiPrefix}/sections/{resolvedTargetId}";

                    model.Entries = await GetApiAsync<List<TimetableEntryDto>>(
                        BuildQuery(endpoint, ("academicYearId", academicYearId), ("semesterNumber", semesterNumber)))
                        .ConfigureAwait(false) ?? new List<TimetableEntryDto>();
                }

                model.ViewScopeLabel = BuildViewScopeLabel(model);
                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                model.ErrorMessage = "Unable to load printable timetable: " + ex.Message;
            }

            return View(model);
        }

        [HttpGet]
        public async Task<ActionResult> ExportPdf(
            string viewType = "section",
            long? targetId = null,
            long? academicYearId = null,
            int? semesterNumber = null)
        {
            string normalizedView = NormalizeViewType(viewType);
            long effectiveTarget = targetId ?? 0;
            if (effectiveTarget <= 0)
            {
                TempData["ErrorMessage"] = "Select a valid Section, Faculty, or Room before exporting PDF.";
                return RedirectToAction("Index", new { tab = "grid", viewType = normalizedView, academicYearId, semesterNumber });
            }

            string url = BuildQuery(
                TimetableApiPrefix + "/export/pdf",
                ("viewType", normalizedView),
                ("targetId", effectiveTarget),
                ("academicYearId", academicYearId),
                ("semesterNumber", semesterNumber));

            HttpResponseMessage response = await CmsApiClientFactory.Instance.GetAsync(url).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                TempData["ErrorMessage"] = $"Timetable PDF export failed with status {(int)response.StatusCode}.";
                return RedirectToAction("Index", new { tab = "grid", viewType = normalizedView, academicYearId, semesterNumber });
            }

            byte[] bytes = await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
            return File(bytes, "application/pdf", $"cms-timetable-{normalizedView}-{effectiveTarget}.pdf");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SavePeriodSlot(UpsertPeriodSlotRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, TimetableApiPrefix + "/periods", request, "Period slot saved.", "periods").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveRoom(UpsertRoomRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, TimetableApiPrefix + "/rooms", request, "Room saved.", "rooms").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveEntry(UpsertTimetableEntryRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, TimetableApiPrefix + "/entries", request, "Timetable class entry scheduled without clashes.", "schedule").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> ToggleEntryStatus(long timetableEntryId, bool isActive)
        {
            return await ExecuteJsonAsync(
                new HttpMethod("PATCH"),
                $"{TimetableApiPrefix}/entries/{timetableEntryId}/status",
                new UpdateTimetableEntryStatusRequest { IsActive = isActive },
                isActive ? "Timetable entry activated." : "Timetable entry deactivated.",
                "grid").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AssignSubstitute(AssignSubstituteRequest request)
        {
            return await ExecuteJsonAsync(HttpMethod.Post, TimetableApiPrefix + "/substitutes", request, "Substitute arrangement assigned and notified.", "substitutes").ConfigureAwait(false);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateSubstituteStatus(long substituteAssignmentId, UpdateSubstituteStatusRequest request)
        {
            return await ExecuteJsonAsync(
                new HttpMethod("PATCH"),
                $"{TimetableApiPrefix}/substitutes/{substituteAssignmentId}/status",
                request,
                $"Substitute arrangement updated to {request?.Status}.",
                "substitutes").ConfigureAwait(false);
        }

        private async Task<ActionResult> ExecuteJsonAsync(HttpMethod method, string url, object payload, string successMessage, string tab)
        {
            try
            {
                string json = JsonConvert.SerializeObject(payload);
                using (HttpRequestMessage req = new HttpRequestMessage(method, url))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage response = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    ApiEnvelope<object> envelope = JsonConvert.DeserializeObject<ApiEnvelope<object>>(body);

                    if (response.IsSuccessStatusCode && envelope != null && envelope.Success)
                    {
                        TempData["StatusMessage"] = successMessage;
                    }
                    else
                    {
                        TempData["ErrorMessage"] = ExtractErrorMessage(envelope?.Error, response);
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Request failed: " + ex.Message;
            }

            return RedirectToAction("Index", new { tab });
        }

        private static string NormalizeViewType(string viewType)
        {
            if (string.Equals(viewType, "faculty", StringComparison.OrdinalIgnoreCase))
            {
                return "faculty";
            }

            if (string.Equals(viewType, "room", StringComparison.OrdinalIgnoreCase))
            {
                return "room";
            }

            return "section";
        }

        private static string BuildViewScopeLabel(TimetableWorkspaceViewModel model)
        {
            if (model.ViewType == "faculty" && model.SelectedFacultyId.HasValue)
            {
                FacultyDirectoryItemDto fac = model.FacultyDirectory.FirstOrDefault(f => f.FacultyId == model.SelectedFacultyId.Value);
                return fac != null ? $"Faculty Schedule: {fac.FullName} ({fac.EmployeeCode})" : $"Faculty #{model.SelectedFacultyId.Value}";
            }

            if (model.ViewType == "room" && model.SelectedRoomId.HasValue)
            {
                RoomDto room = model.Rooms.FirstOrDefault(r => r.RoomId == model.SelectedRoomId.Value);
                return room != null ? $"Room Utilization: {room.RoomCode} - {room.RoomName}" : $"Room #{model.SelectedRoomId.Value}";
            }

            if (model.SelectedSectionId.HasValue)
            {
                SectionDto sec = model.Sections.FirstOrDefault(s => s.SectionId == model.SelectedSectionId.Value);
                return sec != null
                    ? $"Class Timetable: {sec.ProgramCode} Sem {sec.SemesterNumber} Section {sec.SectionCode} ({sec.YearCode})"
                    : $"Section #{model.SelectedSectionId.Value}";
            }

            return "Weekly Academic Timetable";
        }

        private static async Task<T> GetApiAsync<T>(string url)
        {
            HttpResponseMessage response = await CmsApiClientFactory.Instance.GetAsync(url).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"API returned {(int)response.StatusCode} ({response.ReasonPhrase}).");
            }

            ApiEnvelope<T> envelope = JsonConvert.DeserializeObject<ApiEnvelope<T>>(body);
            if (envelope == null || !envelope.Success)
            {
                throw new InvalidOperationException(envelope?.Error?.Detail ?? "Unexpected API envelope failure.");
            }

            return envelope.Data;
        }

        private static async Task<T> TryGetApiAsync<T>(string url) where T : class
        {
            try
            {
                return await GetApiAsync<T>(url).ConfigureAwait(false);
            }
            catch
            {
                return null;
            }
        }

        private static string BuildQuery(string basePath, params (string Key, object Value)[] pairs)
        {
            List<string> queryParts = new List<string>();
            foreach ((string key, object value) in pairs)
            {
                if (value != null)
                {
                    queryParts.Add(Uri.EscapeDataString(key) + "=" + Uri.EscapeDataString(Convert.ToString(value, CultureInfo.InvariantCulture)));
                }
            }

            return queryParts.Count == 0 ? basePath : basePath + "?" + string.Join("&", queryParts);
        }

        private static string ExtractErrorMessage(ProblemDetailsDto error, HttpResponseMessage response)
        {
            if (error != null && !string.IsNullOrWhiteSpace(error.Detail))
            {
                return error.Detail;
            }

            if (error != null && !string.IsNullOrWhiteSpace(error.Title))
            {
                return error.Title;
            }

            return $"API request failed with status {(int)response.StatusCode} ({response.ReasonPhrase}).";
        }
    }
}
