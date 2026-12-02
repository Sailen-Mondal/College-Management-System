// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Frozen CSS and JS bundle registration preserving CSS custom properties and modern JS syntax.

using System.Web.Optimization;

namespace CMS.Web
{
    public static class BundleConfig
    {
        public static void RegisterBundles(BundleCollection bundles)
        {
            // Use raw Bundle rather than WebGrease CssMinify/JsMinify so CSS custom properties and ES6 syntax stay intact.
            var cssBundle = new Bundle("~/Content/cms-css");
            cssBundle.Include("~/Content/css/cms-liquid-glass.css");
            bundles.Add(cssBundle);

            var shellScriptBundle = new Bundle("~/bundles/cms-shell");
            shellScriptBundle.Include("~/Scripts/cms-shell.js");
            bundles.Add(shellScriptBundle);
        }
    }
}
