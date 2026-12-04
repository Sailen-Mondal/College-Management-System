// Author: Anushka
// Date: 2026-12-03
// Purpose: MVC 5 Area registration for Module 13 Student and Parent Portal.

using System.Web.Mvc;

namespace CMS.Web.Areas.Portal
{
    public class PortalAreaRegistration : AreaRegistration
    {
        public override string AreaName => "Portal";

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "Portal_default",
                "Portal/{controller}/{action}/{id}",
                new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Portal.Controllers" }
            );
        }
    }
}
