// Author: Anushka
// Date: 2026-12-02
// Purpose: MVC 5 Area registration for Module 12 (Communication and Outbox) defaulting to HomeController.

using System.Web.Mvc;

namespace CMS.Web.Areas.Communication
{
    public class CommunicationAreaRegistration : AreaRegistration
    {
        public override string AreaName => "Communication";

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "Communication_default",
                "Communication/{controller}/{action}/{id}",
                new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Communication.Controllers" }
            );
        }
    }
}
