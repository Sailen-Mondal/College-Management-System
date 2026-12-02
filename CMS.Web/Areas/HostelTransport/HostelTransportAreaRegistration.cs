// Author: Anushka
// Date: 2026-12-02
// Purpose: MVC 5 Area registration stub for Module 11 (Hostel and Transport).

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
                new { action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.HostelTransport.Controllers" }
            );
        }
    }
}
