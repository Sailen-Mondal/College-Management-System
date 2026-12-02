// Author: Anushka
// Date: 2026-12-02
// Purpose: MVC 5 Area registration stub for Module 10 (Library).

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
                new { action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Library.Controllers" }
            );
        }
    }
}
