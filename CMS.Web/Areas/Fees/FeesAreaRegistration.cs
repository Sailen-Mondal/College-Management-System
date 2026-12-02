// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: MVC 5 Area registration stub for Module 09 (Fees and Finance).

using System.Web.Mvc;

namespace CMS.Web.Areas.Fees
{
    public class FeesAreaRegistration : AreaRegistration
    {
        public override string AreaName => "Fees";

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "Fees_default",
                "Fees/{controller}/{action}/{id}",
                new { action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Fees.Controllers" }
            );
        }
    }
}
