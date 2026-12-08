// Author: Anushka
// Date: 2026-12-03
// Purpose: Thin MVC 5 BFF controller for Module 11 Hostel and Transport delegating to CMS.Api.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Web.Mvc;
using CMS.Models.Common;
using CMS.Models.HostelTransport;
using CMS.Models.MasterData;
using CMS.Web.Areas.HostelTransport.Models;
using CMS.Web.Infrastructure;
using Newtonsoft.Json;

namespace CMS.Web.Areas.HostelTransport.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private const string HtApi = "api/v1/hostel-transport";
        private const string MasterApi = "api/v1/master-data";

        [HttpGet]
        public async Task<ActionResult> Index(string tab = "hostels", long? academicYearId = null)
        {
            HostelTransportWorkspaceViewModel model = new HostelTransportWorkspaceViewModel
            {
                ActiveTab = string.IsNullOrWhiteSpace(tab) ? "hostels" : tab.Trim().ToLowerInvariant(),
                SelectedAcademicYearId = academicYearId,
                StatusMessage = TempData["StatusMessage"] as string ?? string.Empty,
                ErrorMessage = TempData["ErrorMessage"] as string ?? string.Empty
            };

            try
            {
                List<AcademicYearDto> years = await GetApiAsync<List<AcademicYearDto>>(MasterApi + "/academic-years").ConfigureAwait(false);
                model.AcademicYears = years ?? new List<AcademicYearDto>();
                if (!model.SelectedAcademicYearId.HasValue && model.AcademicYears.Count > 0)
                {
                    AcademicYearDto active = model.AcademicYears.FirstOrDefault(y => y.IsCurrentDefault) ?? model.AcademicYears[0];
                    model.SelectedAcademicYearId = active.AcademicYearId;
                }

                Task<List<HostelDto>> hostelsTask = GetApiAsync<List<HostelDto>>(HtApi + "/hostels");
                Task<List<HostelRoomDto>> roomsTask = GetApiAsync<List<HostelRoomDto>>(HtApi + "/hostel-rooms");
                Task<List<HostelAllocationDto>> hAllocTask = TryGetApiAsync<List<HostelAllocationDto>>(HtApi + "/hostel-allocations");
                Task<List<HostelFeeChargeDto>> chargesTask = TryGetApiAsync<List<HostelFeeChargeDto>>(HtApi + "/hostel-charges");
                Task<List<TransportRouteDto>> routesTask = GetApiAsync<List<TransportRouteDto>>(HtApi + "/routes");
                Task<List<TransportStopDto>> stopsTask = GetApiAsync<List<TransportStopDto>>(HtApi + "/stops");
                Task<List<TransportVehicleDto>> vehTask = GetApiAsync<List<TransportVehicleDto>>(HtApi + "/vehicles");
                Task<List<TransportAllocationDto>> tAllocTask = TryGetApiAsync<List<TransportAllocationDto>>(HtApi + "/transport-allocations");

                await Task.WhenAll(hostelsTask, roomsTask, hAllocTask, chargesTask, routesTask, stopsTask, vehTask, tAllocTask).ConfigureAwait(false);

                model.Hostels = hostelsTask.Result ?? new List<HostelDto>();
                model.HostelRooms = roomsTask.Result ?? new List<HostelRoomDto>();
                model.HostelAllocations = hAllocTask.Result ?? new List<HostelAllocationDto>();
                model.HostelCharges = chargesTask.Result ?? new List<HostelFeeChargeDto>();
                model.Routes = routesTask.Result ?? new List<TransportRouteDto>();
                model.Stops = stopsTask.Result ?? new List<TransportStopDto>();
                model.Vehicles = vehTask.Result ?? new List<TransportVehicleDto>();
                model.TransportAllocations = tAllocTask.Result ?? new List<TransportAllocationDto>();
                model.ApiConnected = true;
            }
            catch (Exception ex)
            {
                model.ApiConnected = false;
                if (string.IsNullOrWhiteSpace(model.ErrorMessage))
                {
                    model.ErrorMessage = "Hostel & Transport API error: " + ex.Message;
                }
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveHostel(UpsertHostelRequest request, long? academicYearId)
        {
            await PostActionAsync(HtApi + "/hostels", request, "Hostel master saved.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "hostels", academicYearId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveHostelRoom(UpsertHostelRoomRequest request, long? academicYearId)
        {
            await PostActionAsync(HtApi + "/hostel-rooms", request, "Hostel room saved.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "hostels", academicYearId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AllocateHostelBed(AllocateHostelBedRequest request)
        {
            await PostActionAsync(HtApi + "/hostel-allocations", request, "Hostel bed allocated.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "hostels", academicYearId = request.AcademicYearId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> VacateHostelBed(long allocationId, long? academicYearId)
        {
            await PostActionAsync(HtApi + "/hostel-allocations/" + allocationId + "/vacate", new { }, "Hostel bed vacated.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "hostels", academicYearId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> GenerateHostelCharges(GenerateHostelChargesRequest request)
        {
            await PostActionAsync(HtApi + "/hostel-charges/generate", request, "Monthly hostel and mess charges generated.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "charges", academicYearId = request.AcademicYearId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveRoute(UpsertTransportRouteRequest request, long? academicYearId)
        {
            await PostActionAsync(HtApi + "/routes", request, "Transport route saved.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "transport", academicYearId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveStop(UpsertTransportStopRequest request, long? academicYearId)
        {
            await PostActionAsync(HtApi + "/stops", request, "Transport stop saved.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "transport", academicYearId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SaveVehicle(UpsertTransportVehicleRequest request, long? academicYearId)
        {
            await PostActionAsync(HtApi + "/vehicles", request, "Transport vehicle saved.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "transport", academicYearId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> AssignTransport(AssignTransportPassRequest request)
        {
            await PostActionAsync(HtApi + "/transport-allocations", request, "Transport bus pass assigned.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "transport", academicYearId = request.AcademicYearId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> VacateTransport(long transportAllocationId, long? academicYearId)
        {
            await PostActionAsync(HtApi + "/transport-allocations/" + transportAllocationId + "/vacate", new { }, "Transport bus pass vacated.").ConfigureAwait(false);
            return RedirectToAction("Index", new { tab = "transport", academicYearId });
        }

        private async Task PostActionAsync(string url, object payload, string successText)
        {
            try
            {
                string json = JsonConvert.SerializeObject(payload);
                using (HttpRequestMessage req = new HttpRequestMessage(HttpMethod.Post, url))
                {
                    req.Content = new StringContent(json, Encoding.UTF8, "application/json");
                    HttpResponseMessage resp = await CmsApiClientFactory.Instance.SendAsync(req).ConfigureAwait(false);
                    string body = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
                    ApiEnvelope<object> env = JsonConvert.DeserializeObject<ApiEnvelope<object>>(body);
                    if (resp.IsSuccessStatusCode && env != null && env.Success)
                    {
                        TempData["StatusMessage"] = successText;
                    }
                    else
                    {
                        TempData["ErrorMessage"] = env != null && env.Error != null ? env.Error.Detail : "Operation failed.";
                    }
                }
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "API error: " + ex.Message;
            }
        }

        private static async Task<T> GetApiAsync<T>(string url)
        {
            HttpResponseMessage response = await CmsApiClientFactory.Instance.GetAsync(url).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException(string.Format(CultureInfo.InvariantCulture, "API returned {0}.", (int)response.StatusCode));
            }

            ApiEnvelope<T> envelope = JsonConvert.DeserializeObject<ApiEnvelope<T>>(body);
            if (envelope == null || !envelope.Success)
            {
                throw new InvalidOperationException(envelope != null && envelope.Error != null ? envelope.Error.Detail : "API error.");
            }

            return envelope.Data;
        }

        private static async Task<T> TryGetApiAsync<T>(string url) where T : class, new()
        {
            try
            {
                return await GetApiAsync<T>(url).ConfigureAwait(false) ?? new T();
            }
            catch
            {
                return new T();
            }
        }
    }
}
