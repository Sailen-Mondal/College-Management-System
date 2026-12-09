// Author: Anushka
// Date: 2026-12-03
// Purpose: ViewModel for Attendance period roll-call, shortage alerts, condonation, exam eligibility, and biometric logs.

using System;
using System.Collections.Generic;
using CMS.Models.Attendance;
using CMS.Models.MasterData;
using CMS.Models.Timetable;

namespace CMS.Web.Areas.Attendance.Models
{
    public class AttendanceWorkspaceViewModel
    {
        public bool ApiConnected { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public string ActiveTab { get; set; } = "rollcall";

        public long? SelectedAcademicYearId { get; set; }
        public long? SelectedTimetableEntryId { get; set; }
        public DateTime SelectedDate { get; set; } = DateTime.UtcNow.Date;
        public int SelectedMonth { get; set; } = DateTime.UtcNow.AddMinutes(330).Month;
        public int SelectedYear { get; set; } = DateTime.UtcNow.AddMinutes(330).Year;

        public List<AcademicYearDto> AcademicYears { get; set; } = new List<AcademicYearDto>();
        public List<TimetableEntryDto> TimetableEntries { get; set; } = new List<TimetableEntryDto>();
        public List<StudentRosterItemDto> Roster { get; set; } = new List<StudentRosterItemDto>();
        public Dictionary<long, AttendanceRecordDto> SavedMarkings { get; set; } = new Dictionary<long, AttendanceRecordDto>();
        public List<AttendanceSessionSummaryDto> Sessions { get; set; } = new List<AttendanceSessionSummaryDto>();
        public List<StudentSubjectAttendanceDto> ShortageList { get; set; } = new List<StudentSubjectAttendanceDto>();
        public List<DailyAbsenteeItemDto> DailyAbsentees { get; set; } = new List<DailyAbsenteeItemDto>();
        public List<MonthlyRegisterEntryDto> MonthlyRegister { get; set; } = new List<MonthlyRegisterEntryDto>();
        public List<ExamAttendanceEligibilityDto> EligibilitySummary { get; set; } = new List<ExamAttendanceEligibilityDto>();
        public List<CondonationRequestDto> Condonations { get; set; } = new List<CondonationRequestDto>();
        public List<BiometricPunchLogDto> BiometricLogs { get; set; } = new List<BiometricPunchLogDto>();
    }
}
