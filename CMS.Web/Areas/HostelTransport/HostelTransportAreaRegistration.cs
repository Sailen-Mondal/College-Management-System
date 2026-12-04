// Author: Anushka
// Date: 2026-12-03
// Purpose: MVC 5 Area registration for Module 11 Hostel and Transport.

using System.Web.Mvc;

namespace CMS.Web.Areas.HostelTransport
{
    public class HostelTransportAreaRegistration : AreaRegistration
    {
        public override string AreaName => "HostelTransport";

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "HostelTransport_default",
                "HostelTransport/{controller}/{action}/{id}",
                new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.HostelTransport.Controllers" }
            );
        }
    }
}
