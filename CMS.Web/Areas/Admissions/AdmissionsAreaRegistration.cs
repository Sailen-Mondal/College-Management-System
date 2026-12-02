// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: MVC 5 Area registration stub for Module 03 (Admissions).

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
                new { action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Admissions.Controllers" }
            );
        }
    }
}
