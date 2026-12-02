// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Root home dashboard controller displaying Phase 0 ERP shell readiness and session keepalive endpoint.

using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Web.Mvc;
using CMS.Web.Models;

namespace CMS.Web.Controllers
{
    public class HomeController : Controller
    {
        [HttpGet]
        [AllowAnonymous]
        public ActionResult Index()
        {
            bool demoSeedEnabled;
            bool.TryParse(ConfigurationManager.AppSettings["Seed:DemoDataset"], out demoSeedEnabled);

            HomeDashboardViewModel model = new HomeDashboardViewModel
            {
                InstitutionName = "Vidyasagar Institute of Technology and Management",
                AcademicSessionLabel = "2026-27 (AcademicActive)",
                DisplayDateFormatted = DateTime.UtcNow.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture),
                CurrencyCode = "INR",
                SeedDemoDatasetEnabled = demoSeedEnabled,
                Modules = BuildModuleMatrix()
            };

            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public JsonResult KeepAlive()
        {
            return Json(
                new
                {
                    ok = true,
                    serverTimeUtc = DateTimeOffset.UtcNow.ToString("O")
                },
                JsonRequestBehavior.AllowGet);
        }

        private static IList<ModuleReadinessItem> BuildModuleMatrix()
        {
            return new List<ModuleReadinessItem>
            {
                new ModuleReadinessItem { Sequence = 1, ModuleName = "Auth, RBAC and Users", SchemaName = "auth", AreaName = "Auth", Owner = "Sailen", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 2, ModuleName = "Master Data and Config", SchemaName = "mst", AreaName = "MasterData", Owner = "Anushka", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 3, ModuleName = "Admissions", SchemaName = "adm", AreaName = "Admissions", Owner = "Sailen", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 4, ModuleName = "Student Information System", SchemaName = "sis", AreaName = "Students", Owner = "Sailen", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 5, ModuleName = "Faculty and Staff", SchemaName = "fac", AreaName = "Faculty", Owner = "Anushka", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 6, ModuleName = "Timetable", SchemaName = "tt", AreaName = "Timetable", Owner = "Anushka", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 7, ModuleName = "Attendance", SchemaName = "att", AreaName = "Attendance", Owner = "Anushka", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 8, ModuleName = "Examinations and Results", SchemaName = "exam", AreaName = "Exams", Owner = "Sailen", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 9, ModuleName = "Fees and Finance", SchemaName = "fee", AreaName = "Fees", Owner = "Sailen", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 10, ModuleName = "Library", SchemaName = "lib", AreaName = "Library", Owner = "Anushka", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 11, ModuleName = "Hostel and Transport", SchemaName = "ht", AreaName = "HostelTransport", Owner = "Anushka", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 12, ModuleName = "Communication and Outbox", SchemaName = "comm", AreaName = "Communication", Owner = "Anushka", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 13, ModuleName = "Student and Parent Portal", SchemaName = "sis", AreaName = "Portal", Owner = "Sailen", Status = "Foundation Ready" },
                new ModuleReadinessItem { Sequence = 14, ModuleName = "Reports, Audit and DPDP", SchemaName = "audit, logging", AreaName = "Reports", Owner = "Sailen", Status = "Foundation Ready" }
            };
        }
    }
}
