// Author: Sailen Mondal & Anushka
// Date: 2026-12-03
// Purpose: Root home dashboard controller displaying institutional workspaces, academic session, and session keepalive endpoint.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Mvc;
using CMS.Web.Infrastructure;
using CMS.Web.Models;

namespace CMS.Web.Controllers
{
    public class HomeController : Controller
    {
        [HttpGet]
        [AllowAnonymous]
        public async Task<ActionResult> Index()
        {
            bool apiConnected = await CheckApiLiveAsync();

            HomeDashboardViewModel model = new HomeDashboardViewModel
            {
                InstitutionName = "Vidyasagar Institute of Technology and Management",
                AcademicSessionLabel = "2026-27 (Active Session)",
                DisplayDateFormatted = DateTime.UtcNow.ToString("dd-MMM-yyyy", CultureInfo.InvariantCulture),
                CurrencyCode = "INR",
                ApiConnected = apiConnected,
                Modules = BuildModuleMatrix()
            };

            return View(model);
        }

        private static async Task<bool> CheckApiLiveAsync()
        {
            try
            {
                using (CancellationTokenSource cts = new CancellationTokenSource(TimeSpan.FromSeconds(2)))
                {
                    using (HttpResponseMessage response = await CmsApiClientFactory.Instance.GetAsync("health/live", cts.Token).ConfigureAwait(false))
                    {
                        return response.IsSuccessStatusCode;
                    }
                }
            }
            catch
            {
                return false;
            }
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
                new ModuleReadinessItem { Sequence = 1, ModuleName = "User Access & Security", Category = "Administration", Description = "Roles, permissions, two-factor authentication, and user accounts", AreaName = "Auth" },
                new ModuleReadinessItem { Sequence = 2, ModuleName = "Academic Master Data", Category = "Academics", Description = "Academic years, departments, programs, courses, regulations, and fee heads", AreaName = "MasterData" },
                new ModuleReadinessItem { Sequence = 3, ModuleName = "Admissions", Category = "Enrolment", Description = "Online applications, status tracking, verification, and merit seat allotment", AreaName = "Admissions" },
                new ModuleReadinessItem { Sequence = 4, ModuleName = "Student Records (SIS)", Category = "Academics", Description = "Student directory, Student 360 view, promotions, and certificates", AreaName = "Students" },
                new ModuleReadinessItem { Sequence = 5, ModuleName = "Faculty & Staff", Category = "Administration", Description = "Faculty profiles, course allocations, leave approvals, and feedback", AreaName = "Faculty" },
                new ModuleReadinessItem { Sequence = 6, ModuleName = "Academic Timetable", Category = "Academics", Description = "Period schedules, rooms and labs, clash checks, and substitute faculty", AreaName = "Timetable" },
                new ModuleReadinessItem { Sequence = 7, ModuleName = "Attendance Register", Category = "Academics", Description = "Class roll-call, biometric sync, shortage alerts, and condonations", AreaName = "Attendance" },
                new ModuleReadinessItem { Sequence = 8, ModuleName = "Examinations & Results", Category = "Examinations", Description = "Date sheets, hall ticket eligibility, marks register, SGPA/CGPA, and grade cards", AreaName = "Exams" },
                new ModuleReadinessItem { Sequence = 9, ModuleName = "Fees & Finance", Category = "Finance", Description = "Fee structures, student demands, counter/online receipts, cheques, and Tally export", AreaName = "Fees" },
                new ModuleReadinessItem { Sequence = 10, ModuleName = "Central Library", Category = "Campus Services", Description = "Book catalog, issue and return, reservations, and overdue fine collection", AreaName = "Library" },
                new ModuleReadinessItem { Sequence = 11, ModuleName = "Hostel & Transport", Category = "Campus Services", Description = "Hostel rooms, mess billing, bus routes, stops, and student passes", AreaName = "HostelTransport" },
                new ModuleReadinessItem { Sequence = 12, ModuleName = "Campus Communication", Category = "Engagement", Description = "Official notices, event calendar, notifications, and student helpdesk", AreaName = "Communication" },
                new ModuleReadinessItem { Sequence = 13, ModuleName = "Student & Parent Portal", Category = "Self-Service", Description = "Personal timetable, attendance summary, fee dues, results, and profile requests", AreaName = "Portal" },
                new ModuleReadinessItem { Sequence = 14, ModuleName = "Reports, MIS & Compliance", Category = "Governance", Description = "Executive KPIs, NAAC reports, audit trails, and DPDP consent compliance", AreaName = "Reports" }
            };
        }
    }
}
