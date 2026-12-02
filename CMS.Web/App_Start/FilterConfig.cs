// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Global MVC filter registration for error handling.

using System.Web.Mvc;

namespace CMS.Web
{
    public static class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
        }
    }
}
