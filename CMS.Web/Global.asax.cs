// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: MVC 5 application startup configuring TLS 1.2, connection pooling, areas, routes, filters, and bundles.

using System.Net;
using System.Web;
using System.Web.Helpers;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using CMS.Models.Common;
using CMS.Web.Infrastructure;

namespace CMS.Web
{
    public class MvcApplication : HttpApplication
    {
        protected void Application_Start()
        {
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            ServicePointManager.DefaultConnectionLimit = 64;
            ServicePointManager.DnsRefreshTimeout = 120000;
            CmsApiClientFactory.ConfigureServicePoint();

            // OWIN cookie stores only cms_sid; align anti-forgery unique claim accordingly.
            AntiForgeryConfig.UniqueClaimTypeIdentifier = SecurityConstants.OwinSessionIdClaim;
            MvcHandler.DisableMvcResponseHeader = true;

            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
        }
    }
}
