// Author: Anushka
// Date: 2026-12-03
// Purpose: MVC 5 Area registration for Module 08 Examinations and Results.

using System.Web.Mvc;

namespace CMS.Web.Areas.Exams
{
    public class ExamsAreaRegistration : AreaRegistration
    {
        public override string AreaName => "Exams";

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "Exams_default",
                "Exams/{controller}/{action}/{id}",
                new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Exams.Controllers" }
            );
        }
    }
}
