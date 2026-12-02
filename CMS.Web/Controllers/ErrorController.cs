// Author: Anushka
// Date: 2026-12-02
// Purpose: Friendly Liquid Glass HTTP 403, 404, and 500 error controller skipping raw IIS error overrides.

using System.Web.Mvc;
using CMS.Models.Common;

namespace CMS.Web.Controllers
{
    [AllowAnonymous]
    public class ErrorController : Controller
    {
        [HttpGet]
        public ActionResult Forbidden()
        {
            Response.StatusCode = 403;
            Response.TrySkipIisCustomErrors = true;
            ViewBag.CorrelationId = ResolveCorrelationId();
            return View("Forbidden");
        }

        [HttpGet]
        public ActionResult NotFound()
        {
            Response.StatusCode = 404;
            Response.TrySkipIisCustomErrors = true;
            ViewBag.CorrelationId = ResolveCorrelationId();
            return View("NotFound");
        }

        [HttpGet]
        public ActionResult ServerError()
        {
            Response.StatusCode = 500;
            Response.TrySkipIisCustomErrors = true;
            ViewBag.CorrelationId = ResolveCorrelationId();
            return View("ServerError");
        }

        private string ResolveCorrelationId()
        {
            if (HttpContext == null)
            {
                return null;
            }

            return HttpContext.Items[SecurityConstants.CorrelationIdHeader] as string;
        }
    }
}
