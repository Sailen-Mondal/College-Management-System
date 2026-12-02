// Author: Anushka
// Date: 2026-12-02
// Purpose: MVC 5 Area registration stub for Module 07 (Attendance).

using System.Web.Mvc;

namespace CMS.Web.Areas.Attendance
{
    public class AttendanceAreaRegistration : AreaRegistration
    {
        public override string AreaName => "Attendance";

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "Attendance_default",
                "Attendance/{controller}/{action}/{id}",
                new { action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Attendance.Controllers" }
            );
        }
    }
}
