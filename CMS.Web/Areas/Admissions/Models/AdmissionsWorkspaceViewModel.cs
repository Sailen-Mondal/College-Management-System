// Author: Anushka
// Date: 2026-12-03
// Purpose: ViewModel for Module 03 Admissions public portal, scrutiny desk, merit generation, and analytics.

using System.Collections.Generic;
using CMS.Models.Admissions;

namespace CMS.Web.Areas.Admissions.Models
{
    public sealed class AdmissionsWorkspaceViewModel
    {
        public string ActiveTab { get; set; } = "scrutiny";
        public long? SelectedCycleId { get; set; }
        public string TrackNo { get; set; } = string.Empty;
        public string TrackMobile { get; set; } = string.Empty;
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool ApiConnected { get; set; }
        public List<AdmissionCycleDto> Cycles { get; set; } = new List<AdmissionCycleDto>();
        public List<AdmissionApplicationDto> Applications { get; set; } = new List<AdmissionApplicationDto>();
        public AdmissionApplicationDto TrackedApplication { get; set; }
        public List<AdmissionAnalyticsItemDto> Analytics { get; set; } = new List<AdmissionAnalyticsItemDto>();
    }
}
