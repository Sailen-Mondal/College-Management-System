// Author: Anushka
// Date: 2026-12-02
// Purpose: ViewModel for the Master Data & Configuration MVC BFF workspace (FR-MST-01..05).

using System.Collections.Generic;
using CMS.Models.MasterData;

namespace CMS.Web.Areas.MasterData.Models
{
    public class MasterDataWorkspaceViewModel
    {
        public bool ApiConnected { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public string ActiveTab { get; set; } = "years";

        public InstitutionProfileDto Institution { get; set; } = new InstitutionProfileDto();
        public List<AcademicYearDto> AcademicYears { get; set; } = new List<AcademicYearDto>();
        public List<DepartmentDto> Departments { get; set; } = new List<DepartmentDto>();
        public List<ProgramDto> Programs { get; set; } = new List<ProgramDto>();
        public List<CourseDto> Courses { get; set; } = new List<CourseDto>();
        public List<SectionDto> Sections { get; set; } = new List<SectionDto>();
        public List<RegulationDto> Regulations { get; set; } = new List<RegulationDto>();
        public List<FeeHeadDto> FeeHeads { get; set; } = new List<FeeHeadDto>();
        public List<HolidayDto> Holidays { get; set; } = new List<HolidayDto>();
        public MasterBulkImportResultDto LastImportResult { get; set; }
    }
}
