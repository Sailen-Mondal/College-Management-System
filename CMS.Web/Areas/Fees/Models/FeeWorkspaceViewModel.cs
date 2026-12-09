// Author: Anushka
// Date: 2026-12-03
// Purpose: ViewModel for Module 09 Fees and Finance workspace.

using System.Collections.Generic;
using CMS.Models.Fees;
using CMS.Models.MasterData;

namespace CMS.Web.Areas.Fees.Models
{
    public sealed class FeeWorkspaceViewModel
    {
        public string ActiveTab { get; set; } = "demands";
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool ApiConnected { get; set; }
        public List<AcademicYearDto> AcademicYears { get; set; } = new List<AcademicYearDto>();
        public List<ProgramDto> Programs { get; set; } = new List<ProgramDto>();
        public List<FeeStructureDto> Structures { get; set; } = new List<FeeStructureDto>();
        public List<StudentFeeDemandDto> Demands { get; set; } = new List<StudentFeeDemandDto>();
        public List<FeePaymentDto> Payments { get; set; } = new List<FeePaymentDto>();
        public List<FeeConcessionDto> Concessions { get; set; } = new List<FeeConcessionDto>();
        public List<FeeRefundDto> Refunds { get; set; } = new List<FeeRefundDto>();
    }
}
