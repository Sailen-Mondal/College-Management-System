// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Assembly metadata and OWIN startup registration for CMS.Web ASP.NET MVC 5 BFF.

using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Owin;

[assembly: AssemblyTitle("CMS.Web")]
[assembly: AssemblyDescription("College Management System ASP.NET MVC 5 Presentation BFF")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("College Management System")]
[assembly: AssemblyProduct("College Management System")]
[assembly: AssemblyCopyright("Copyright 2026 Sailen Mondal and Anushka")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]
[assembly: ComVisible(false)]
[assembly: Guid("b1000001-0001-0000-0000-000000000001")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]
[assembly: OwinStartup(typeof(CMS.Web.Startup))]
