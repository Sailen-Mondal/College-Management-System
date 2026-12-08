// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Global MVC filter registration for error handling and mandatory password change enforcement.

using System;
using System.Security.Claims;
using System.Web.Mvc;

namespace CMS.Web
{
    public static class FilterConfig
    {
        public static void RegisterGlobalFilters(GlobalFilterCollection filters)
        {
            filters.Add(new HandleErrorAttribute());
            filters.Add(new MustChangePasswordFilter());
        }
    }

    internal sealed class MustChangePasswordFilter : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext filterContext)
        {
            if (filterContext == null || filterContext.HttpContext == null)
            {
                return;
            }

            ClaimsPrincipal principal = filterContext.HttpContext.User as ClaimsPrincipal;
            if (principal == null || principal.Identity == null || !principal.Identity.IsAuthenticated)
            {
                return;
            }

            Claim mustChange = principal.FindFirst("cms_must_change_pwd");
            if (mustChange == null || !string.Equals(mustChange.Value, "true", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            string area = filterContext.RouteData.DataTokens["area"] as string ?? string.Empty;
            string controller = filterContext.ActionDescriptor != null && filterContext.ActionDescriptor.ControllerDescriptor != null
                ? filterContext.ActionDescriptor.ControllerDescriptor.ControllerName
                : string.Empty;
            string action = filterContext.ActionDescriptor != null
                ? filterContext.ActionDescriptor.ActionName
                : string.Empty;

            if (string.Equals(area, "Auth", StringComparison.OrdinalIgnoreCase)
                && string.Equals(controller, "Account", StringComparison.OrdinalIgnoreCase)
                && (string.Equals(action, "ChangePassword", StringComparison.OrdinalIgnoreCase)
                    || string.Equals(action, "Logout", StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            if (string.IsNullOrEmpty(area)
                && string.Equals(controller, "Home", StringComparison.OrdinalIgnoreCase)
                && string.Equals(action, "KeepAlive", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            filterContext.Result = new RedirectResult("~/Auth/Account/ChangePassword?forced=true");
        }
    }
}
