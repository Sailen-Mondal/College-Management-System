// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Frozen root route table for CMS.Web MVC 5 presentation layer.

using System.Web.Mvc;
using System.Web.Routing;

namespace CMS.Web
{
    public static class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Controllers" }
            );
        }
    }
}
