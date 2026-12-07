// Author: Sailen Mondal & Anushka
// Date: 2026-12-03
// Purpose: Strongly-typed view models for the college home workspace dashboard and department modules.

using System.Collections.Generic;

namespace CMS.Web.Models
{
    public class ModuleReadinessItem
    {
        public int Sequence { get; set; }

        public string ModuleName { get; set; }

        public string Description { get; set; }

        public string AreaName { get; set; }

        public string Category { get; set; }
    }

    public class HomeDashboardViewModel
    {
        public string InstitutionName { get; set; }

        public string AcademicSessionLabel { get; set; }

        public string DisplayDateFormatted { get; set; }

        public string CurrencyCode { get; set; }

        public bool ApiConnected { get; set; }

        public IList<ModuleReadinessItem> Modules { get; set; } = new List<ModuleReadinessItem>();
    }
}
