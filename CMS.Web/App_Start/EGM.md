# CMS.Web/App_Start

## Overview
ASP.NET MVC 5 and OWIN startup configuration package for `CMS.Web`. Registers unminified CSS/JS shell bundles, global MVC filters, root route mappings, and server-side-backed `CMS.Session` OWIN cookie authentication.

## Interface
- `BundleConfig.cs:BundleConfig.RegisterBundles(BundleCollection bundles)` - Registers unminified `~/Content/cms-css` (`~/Content/css/cms-liquid-glass.css`) and `~/bundles/cms-shell` (`~/Scripts/cms-shell.js`) bundles.
- `FilterConfig.cs:FilterConfig.RegisterGlobalFilters(GlobalFilterCollection filters)` - Registers `HandleErrorAttribute` globally.
- `RouteConfig.cs:RouteConfig.RegisterRoutes(RouteCollection routes)` - Ignores `{resource}.axd/{*pathInfo}` and maps `"Default"` (`{controller}/{action}/{id}`, default `Home/Index`) constrained to `CMS.Web.Controllers`.
- `Startup.Auth.cs:Startup.CookieAuthenticationType` - Constant `"ApplicationCookie"`.
- `Startup.Auth.cs:Startup.Configuration(IAppBuilder app)` and `Startup.ConfigureAuth(IAppBuilder app)` - Configures OWIN `CookieAuthenticationMiddleware` (`CMS.Session`).

## Invariants
- `BundleConfig` uses raw `Bundle` rather than `StyleBundle`/`ScriptBundle` so WebGrease minification does not break CSS custom properties or ES6 JavaScript syntax.
- `RouteConfig` isolates root route resolution strictly to `CMS.Web.Controllers` so Area controllers do not collide.
- `Startup.ConfigureAuth` enforces `SessionTimeoutMinutes >= 5` (default `30`), `CookieHttpOnly = true`, `CookieSameSite = SameSiteMode.Lax`, `SystemWebCookieManager`, `LoginPath = "/Auth/Account/Login"`, `LogoutPath = "/Auth/Account/Logout"`, and sliding expiration.

## Side Effects
- Mutates `BundleTable.Bundles`, `GlobalFilters.Filters`, `RouteTable.Routes`, and the OWIN `IAppBuilder` pipeline.
- Reads `SessionCookieSecure` and `SessionTimeoutMinutes` from `ConfigurationManager.AppSettings`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
