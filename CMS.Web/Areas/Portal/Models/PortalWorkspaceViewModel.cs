// Author: Anushka
// Date: 2026-12-03
// Purpose: ViewModel for Student and Parent unified self-service Portal.

using System.Collections.Generic;
using CMS.Models.Attendance;
using CMS.Models.Portal;

namespace CMS.Web.Areas.Portal.Models
{
    public sealed class PortalWorkspaceViewModel
    {
        public long? SelectedStudentId { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool ApiConnected { get; set; }
        public StudentPortalDashboardDto Dashboard { get; set; } = new StudentPortalDashboardDto();
        public List<StudentSubjectAttendanceDto> SubjectAttendance { get; set; } = new List<StudentSubjectAttendanceDto>();
    }
}
