// Author: Anushka
// Date: 2026-12-03
// Purpose: Strongly typed ViewModel for Hostel and Transport operations workspace.

using System.Collections.Generic;
using CMS.Models.HostelTransport;
using CMS.Models.MasterData;

namespace CMS.Web.Areas.HostelTransport.Models
{
    public sealed class HostelTransportWorkspaceViewModel
    {
        public string ActiveTab { get; set; } = "hostels";
        public long? SelectedAcademicYearId { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool ApiConnected { get; set; }
        public List<AcademicYearDto> AcademicYears { get; set; } = new List<AcademicYearDto>();
        public List<HostelDto> Hostels { get; set; } = new List<HostelDto>();
        public List<HostelRoomDto> HostelRooms { get; set; } = new List<HostelRoomDto>();
        public List<HostelAllocationDto> HostelAllocations { get; set; } = new List<HostelAllocationDto>();
        public List<HostelFeeChargeDto> HostelCharges { get; set; } = new List<HostelFeeChargeDto>();
        public List<TransportRouteDto> Routes { get; set; } = new List<TransportRouteDto>();
        public List<TransportStopDto> Stops { get; set; } = new List<TransportStopDto>();
        public List<TransportVehicleDto> Vehicles { get; set; } = new List<TransportVehicleDto>();
        public List<TransportAllocationDto> TransportAllocations { get; set; } = new List<TransportAllocationDto>();
    }
}
