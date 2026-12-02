// Author: Anushka
// Date: 2026-12-02
// Purpose: ViewModel for the Module 05 Faculty & Staff Management MVC BFF workspace (FR-FAC-01..06).

using System.Collections.Generic;
using CMS.Models.Faculty;
using CMS.Models.MasterData;

namespace CMS.Web.Areas.Faculty.Models
{
    public class FacultyWorkspaceViewModel
    {
        public bool ApiConnected { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public string ActiveTab { get; set; } = "profiles";

        public long? SelectedDepartmentId { get; set; }
        public long? SelectedAcademicYearId { get; set; }
        public long? SelectedFacultyId { get; set; }
        public int PayrollYear { get; set; } = 2026;
        public int PayrollMonth { get; set; } = 10;

        public List<DepartmentDto> Departments { get; set; } = new List<DepartmentDto>();
        public List<AcademicYearDto> AcademicYears { get; set; } = new List<AcademicYearDto>();
        public List<CourseDto> Courses { get; set; } = new List<CourseDto>();
        public List<SectionDto> Sections { get; set; } = new List<SectionDto>();

        public List<FacultyDirectoryItemDto> Directory { get; set; } = new List<FacultyDirectoryItemDto>();
        public List<FacultyProfileDto> Profiles { get; set; } = new List<FacultyProfileDto>();
        public List<SubjectAllocationDto> Allocations { get; set; } = new List<SubjectAllocationDto>();
        public List<LeaveTypeDto> LeaveTypes { get; set; } = new List<LeaveTypeDto>();
        public List<LeaveBalanceDto> LeaveBalances { get; set; } = new List<LeaveBalanceDto>();
        public List<FacultyLeaveRequestDto> LeaveRequests { get; set; } = new List<FacultyLeaveRequestDto>();
        public List<FacultyWorkloadItemDto> WorkloadItems { get; set; } = new List<FacultyWorkloadItemDto>();
        public List<FacultyPayrollMonthlyDto> PayrollRows { get; set; } = new List<FacultyPayrollMonthlyDto>();
        public List<FacultyFeedbackSummaryDto> FeedbackSummaries { get; set; } = new List<FacultyFeedbackSummaryDto>();
        public List<FacultyFeedbackCommentDto> FeedbackComments { get; set; } = new List<FacultyFeedbackCommentDto>();
    }
}
