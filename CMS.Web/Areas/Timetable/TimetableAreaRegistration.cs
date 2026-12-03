// Author: Anushka
// Date: 2026-12-02
// Purpose: MVC 5 Area registration for Module 06 (Timetable) defaulting to HomeController.

using System.Web.Mvc;

namespace CMS.Web.Areas.Timetable
{
    public class TimetableAreaRegistration : AreaRegistration
    {
        public override string AreaName => "Timetable";

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "Timetable_default",
                "Timetable/{controller}/{action}/{id}",
                new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Timetable.Controllers" }
            );
        }
    }
}
