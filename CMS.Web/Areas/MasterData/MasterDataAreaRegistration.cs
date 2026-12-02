// Author: Anushka
// Date: 2026-12-02
// Purpose: MVC 5 Area registration for Module 02 (Master Data and Configuration) defaulting to HomeController.

using System.Web.Mvc;

namespace CMS.Web.Areas.MasterData
{
    public class MasterDataAreaRegistration : AreaRegistration
    {
        public override string AreaName => "MasterData";

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "MasterData_default",
                "MasterData/{controller}/{action}/{id}",
                new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.MasterData.Controllers" }
            );
        }
    }
}
