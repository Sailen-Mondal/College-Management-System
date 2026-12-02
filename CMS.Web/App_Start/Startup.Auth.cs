// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: OWIN cookie authentication setup storing only the opaque cms_sid session identifier in browser cookies.

using System;
using System.Configuration;
using Microsoft.Owin;
using Microsoft.Owin.Host.SystemWeb;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
using Owin;

namespace CMS.Web
{
    public partial class Startup
    {
        public const string CookieAuthenticationType = "ApplicationCookie";

        public void Configuration(IAppBuilder app)
        {
            ConfigureAuth(app);
        }

        public void ConfigureAuth(IAppBuilder app)
        {
            bool useSecureCookie;
            if (!bool.TryParse(ConfigurationManager.AppSettings["SessionCookieSecure"], out useSecureCookie))
            {
                useSecureCookie = false;
            }

            int timeoutMinutes;
            if (!int.TryParse(ConfigurationManager.AppSettings["SessionTimeoutMinutes"], out timeoutMinutes) || timeoutMinutes < 5)
            {
                timeoutMinutes = 30;
            }

            // Cookie carries only cms_sid and display identity; JWT and refresh tokens stay server-side in ITokenVault.
            app.UseCookieAuthentication(new CookieAuthenticationOptions
            {
                AuthenticationType = CookieAuthenticationType,
                AuthenticationMode = AuthenticationMode.Active,
                CookieName = "CMS.Session",
                CookieHttpOnly = true,
                CookieSameSite = SameSiteMode.Lax,
                CookieSecure = useSecureCookie ? CookieSecureOption.Always : CookieSecureOption.SameAsRequest,
                CookieManager = new SystemWebCookieManager(),
                LoginPath = new PathString("/Auth/Account/Login"),
                LogoutPath = new PathString("/Auth/Account/Logout"),
                ExpireTimeSpan = TimeSpan.FromMinutes(timeoutMinutes),
                SlidingExpiration = true
            });
        }
    }
}
