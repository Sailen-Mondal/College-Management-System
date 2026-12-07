// Author: Anushka
// Date: 2026-12-02
// Purpose: MVC 5 Area registration stub for Module 05 (Faculty and Staff).

using System.Web.Mvc;

namespace CMS.Web.Areas.Faculty
{
    public class FacultyAreaRegistration : AreaRegistration
    {
        public override string AreaName => "Faculty";

        public override void RegisterArea(AreaRegistrationContext context)
        {
            context.MapRoute(
                "Faculty_default",
                "Faculty/{controller}/{action}/{id}",
                new { controller = "Home", action = "Index", id = UrlParameter.Optional },
                namespaces: new[] { "CMS.Web.Areas.Faculty.Controllers" }
            );
        }
    }
}
