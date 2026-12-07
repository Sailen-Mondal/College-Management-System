// Author: Anushka
// Date: 2026-12-03
// Purpose: MVC 5 Area registration for Module 07 (Attendance) defaulting to HomeController.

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
                new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Attendance.Controllers" }
            );
        }
    }
}
