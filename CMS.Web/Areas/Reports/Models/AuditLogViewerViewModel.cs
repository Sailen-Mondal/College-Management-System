// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: ViewModel for the paginated Audit Log Viewer and governance reporting workspace (FR-RPT-04).

using System.Collections.Generic;
using CMS.Models.Audit;
using CMS.Models.Common;

namespace CMS.Web.Areas.Reports.Models
{
    public class AuditLogViewerViewModel
    {
        public string ModuleCode { get; set; } = string.Empty;

        public string EntityName { get; set; } = string.Empty;

        public string Action { get; set; } = string.Empty;

        public string SearchTerm { get; set; } = string.Empty;

        public string CorrelationId { get; set; } = string.Empty;

        public string FromUtc { get; set; } = string.Empty;

        public string ToUtc { get; set; } = string.Empty;

        public int PageNumber { get; set; } = 1;

        public int PageSize { get; set; } = 25;

        public bool ApiConnected { get; set; }

        public string ErrorMessage { get; set; } = string.Empty;

        public PagedResult<AuditLogEntryDto> Logs { get; set; } = new PagedResult<AuditLogEntryDto>();

        public IList<string> ModuleOptions { get; set; } = new List<string>
        {
            "AUTH", "MST", "ADM", "SIS", "FAC", "TT", "ATT",
            "EXAM", "FEE", "LIB", "HT", "COMM", "POR", "RPT"
        };

        public IList<string> ActionOptions { get; set; } = new List<string>
        {
            "CREATE", "UPDATE", "DELETE", "LOGIN", "LOGIN_FAILED",
            "ACCOUNT_LOCKED", "TWO_FACTOR_CHALLENGED", "LOGOUT",
            "PASSWORD_CHANGED", "PASSWORD_RESET", "ADMIN_PASSWORD_RESET",
            "USER_CREATED", "USER_UPDATED", "USER_STATUS_CHANGED",
            "SESSION_REVOKED", "ALL_SESSIONS_REVOKED"
        };
    }
}
