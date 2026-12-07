// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: OWIN cookie authentication setup storing only the opaque cms_sid session identifier in browser cookies.

using System;
using System.Configuration;
using System.Security.Claims;
using System.Threading.Tasks;
using CMS.Models.Common;
using CMS.Web.Infrastructure;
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
                SlidingExpiration = true,
                Provider = new CookieAuthenticationProvider
                {
                    OnValidateIdentity = context =>
                    {
                        Claim sidClaim = context.Identity != null
                            ? context.Identity.FindFirst(SecurityConstants.OwinSessionIdClaim)
                            : null;
                        string sid = sidClaim != null ? sidClaim.Value : null;
                        if (string.IsNullOrWhiteSpace(sid) || InMemoryTokenVault.Shared.Get(sid) == null)
                        {
                            // Reject stale OWIN cookies left across IIS Express / AppDomain restarts when the in-memory vault resets.
                            context.RejectIdentity();
                            context.OwinContext.Authentication.SignOut(CookieAuthenticationType);
                        }

                        return Task.FromResult(0);
                    }
                }
            });
        }
    }
}
