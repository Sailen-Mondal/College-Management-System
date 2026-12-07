// Author: Anushka
// Date: 2026-12-03
// Purpose: MVC 5 Area registration for Module 03 Admissions.

using System.Web.Mvc;

namespace CMS.Web.Areas.Admissions
{
    public class AdmissionsAreaRegistration : AreaRegistration
    {
        public override string AreaName => "Admissions";

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "Admissions_default",
                "Admissions/{controller}/{action}/{id}",
                new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Admissions.Controllers" }
            );
        }
    }
}
