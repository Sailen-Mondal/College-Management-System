// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Strongly-typed view models for the Phase 0 home dashboard shell and module readiness matrix.

using System.Collections.Generic;

namespace CMS.Web.Models
{
    public class ModuleReadinessItem
    {
        public int Sequence { get; set; }

        public string ModuleName { get; set; }

        public string SchemaName { get; set; }

        public string AreaName { get; set; }

        public string Owner { get; set; }

        public string Status { get; set; }
    }

    public class HomeDashboardViewModel
    {
        public string InstitutionName { get; set; }

        public string AcademicSessionLabel { get; set; }

        public string DisplayDateFormatted { get; set; }

        public string CurrencyCode { get; set; }

        public bool SeedDemoDatasetEnabled { get; set; }

        public IList<ModuleReadinessItem> Modules { get; set; } = new List<ModuleReadinessItem>();
    }
}
