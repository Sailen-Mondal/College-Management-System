// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: MVC 5 Area registration stub for Module 04 (Student Information System).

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
                new { action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Students.Controllers" }
            );
        }
    }
}
