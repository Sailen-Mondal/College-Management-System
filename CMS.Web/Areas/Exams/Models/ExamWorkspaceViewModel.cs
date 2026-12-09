// Author: Anushka
// Date: 2026-12-03
// Purpose: ViewModel for Module 08 Examinations, Hall Tickets, Marks Entry, and Results workspace.

using System.Collections.Generic;
using CMS.Models.Exams;
using CMS.Models.Faculty;
using CMS.Models.MasterData;
using CMS.Models.Students;
using CMS.Models.Timetable;

namespace CMS.Web.Areas.Exams.Models
{
    public sealed class ExamWorkspaceViewModel
    {
        public string ActiveTab { get; set; } = "datesheet";
        public long? SelectedCycleId { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool ApiConnected { get; set; }
        public List<AcademicYearDto> AcademicYears { get; set; } = new List<AcademicYearDto>();
        public List<RegulationDto> Regulations { get; set; } = new List<RegulationDto>();
        public List<CourseDto> Courses { get; set; } = new List<CourseDto>();
        public List<RoomDto> Rooms { get; set; } = new List<RoomDto>();
        public List<FacultyDirectoryItemDto> FacultyDirectory { get; set; } = new List<FacultyDirectoryItemDto>();
        public List<ExamTypeDto> Types { get; set; } = new List<ExamTypeDto>();
        public List<ExamCycleDto> Cycles { get; set; } = new List<ExamCycleDto>();
        public List<ExamDateSheetItemDto> DateSheet { get; set; } = new List<ExamDateSheetItemDto>();
        public List<HallTicketDto> HallTickets { get; set; } = new List<HallTicketDto>();
        public List<ExamMarkDto> Marks { get; set; } = new List<ExamMarkDto>();
        public List<StudentSemesterResultDto> Results { get; set; } = new List<StudentSemesterResultDto>();
        public ExamAnalyticsDto Analytics { get; set; }
        public List<StudentProfileDto> Students { get; set; } = new List<StudentProfileDto>();
    }
}
