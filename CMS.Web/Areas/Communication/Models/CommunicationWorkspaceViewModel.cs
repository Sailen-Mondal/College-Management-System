// Author: Anushka
// Date: 2026-12-02
// Purpose: ViewModel for Communication Outbox, Templates, and In-App SMS Sandbox MVC BFF workspace.

using System.Collections.Generic;
using CMS.Models.Communication;

namespace CMS.Web.Areas.Communication.Models
{
    public class CommunicationWorkspaceViewModel
    {
        public bool ApiConnected { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public string ActiveTab { get; set; } = "outbox";

        public List<OutboxJobSummaryDto> OutboxJobs { get; set; } = new List<OutboxJobSummaryDto>();
        public List<NotificationTemplateDto> Templates { get; set; } = new List<NotificationTemplateDto>();
        public List<SmsSandboxMessageDto> SmsSandboxMessages { get; set; } = new List<SmsSandboxMessageDto>();
    }
}
