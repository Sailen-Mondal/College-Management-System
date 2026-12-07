// Author: Anushka
// Date: 2026-12-03
// Purpose: ViewModel for Module 14 MIS KPI Dashboard, NAAC Regulatory Reports, and DPDP Compliance workbench.

using System.Collections.Generic;
using CMS.Models.Reports;

namespace CMS.Web.Areas.Reports.Models
{
    public sealed class MisAndDpdpViewModel
    {
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool ApiConnected { get; set; }
        public ExecutiveKpiSummaryDto Kpis { get; set; } = new ExecutiveKpiSummaryDto();
        public List<NaacProgramProfileDto> NaacPrograms { get; set; } = new List<NaacProgramProfileDto>();
        public List<DpdpConsentRecordDto> Consents { get; set; } = new List<DpdpConsentRecordDto>();
        public List<DpdpErasureRequestDto> Erasures { get; set; } = new List<DpdpErasureRequestDto>();
    }
}
