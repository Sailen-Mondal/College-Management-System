// Author: Anushka
// Date: 2026-12-03
// Purpose: MVC 5 Area registration for Module 04 Students (SIS).

using System.Web.Mvc;

namespace CMS.Web.Areas.Students
{
    public class StudentsAreaRegistration : AreaRegistration
    {
        public override string AreaName => "Students";

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "Students_default",
                "Students/{controller}/{action}/{id}",
                new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Students.Controllers" }
            );
        }
    }
}
