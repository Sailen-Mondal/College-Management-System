// Author: Anushka
// Date: 2026-12-03
// Purpose: MVC 5 Area registration for Module 10 Library (FR-LIB-01..04).

using System.Web.Mvc;

namespace CMS.Web.Areas.Library
{
    public class LibraryAreaRegistration : AreaRegistration
    {
        public override string AreaName => "Library";

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "Library_default",
                "Library/{controller}/{action}/{id}",
                new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Library.Controllers" }
            );
        }
    }
}
