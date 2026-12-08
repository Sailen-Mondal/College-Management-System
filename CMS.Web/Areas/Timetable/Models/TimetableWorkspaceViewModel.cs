// Author: Anushka
// Date: 2026-12-02
// Purpose: ViewModel for the Module 06 Timetable MVC BFF workspace and printable A4 matrix (FR-TT-01..04).

using System;
using System.Collections.Generic;
using CMS.Models.Faculty;
using CMS.Models.MasterData;
using CMS.Models.Timetable;

namespace CMS.Web.Areas.Timetable.Models
{
    public class TimetableWorkspaceViewModel
    {
        public bool ApiConnected { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public string ActiveTab { get; set; } = "grid";

        public string ViewType { get; set; } = "section";
        public long? SelectedAcademicYearId { get; set; }
        public int? SelectedSemesterNumber { get; set; }
        public long? SelectedSectionId { get; set; }
        public long? SelectedFacultyId { get; set; }
        public long? SelectedRoomId { get; set; }
        public string SelectedLabBatch { get; set; } = string.Empty;
        public string ViewScopeLabel { get; set; } = "Weekly Timetable";
        public long? CheckSubEntryId { get; set; }
        public DateTime? CheckSubDate { get; set; }

        public List<AcademicYearDto> AcademicYears { get; set; } = new List<AcademicYearDto>();
        public List<DepartmentDto> Departments { get; set; } = new List<DepartmentDto>();
        public List<CourseDto> Courses { get; set; } = new List<CourseDto>();
        public List<SectionDto> Sections { get; set; } = new List<SectionDto>();
        public List<FacultyDirectoryItemDto> FacultyDirectory { get; set; } = new List<FacultyDirectoryItemDto>();
        public List<FacultyLeaveRequestDto> ApprovedLeaves { get; set; } = new List<FacultyLeaveRequestDto>();

        public List<PeriodSlotDto> PeriodSlots { get; set; } = new List<PeriodSlotDto>();
        public List<RoomDto> Rooms { get; set; } = new List<RoomDto>();
        public List<TimetableEntryDto> Entries { get; set; } = new List<TimetableEntryDto>();
        public List<TimetableEntryDto> AllEntries { get; set; } = new List<TimetableEntryDto>();
        public List<TimetableSubstituteDto> Substitutes { get; set; } = new List<TimetableSubstituteDto>();
        public List<AvailableSubstituteDto> AvailableSubstitutes { get; set; } = new List<AvailableSubstituteDto>();
    }
}
