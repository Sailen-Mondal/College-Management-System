// Author: Anushka
// Date: 2026-12-03
// Purpose: ViewModel for Communication Hub (Notices, Notification Bell, Events Calendar, Helpdesk, Outbox, Templates, SMS Sandbox).

using System.Collections.Generic;
using CMS.Models.Communication;
using CMS.Models.MasterData;

namespace CMS.Web.Areas.Communication.Models
{
    public class CommunicationWorkspaceViewModel
    {
        public bool ApiConnected { get; set; }
        public bool CanManageCommunication { get; set; }
        public bool CanViewOutboxAdmin { get; set; }
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public string ActiveTab { get; set; } = "notices";

        public string FilterCategory { get; set; }
        public string FilterStatus { get; set; }
        public string SearchTerm { get; set; }
        public long? SelectedNoticeId { get; set; }
        public long? SelectedTicketId { get; set; }
        public int UnreadNotificationCount { get; set; }

        public List<NoticeDto> Notices { get; set; } = new List<NoticeDto>();
        public NoticeDto SelectedNotice { get; set; }
        public List<InAppNotificationDto> Notifications { get; set; } = new List<InAppNotificationDto>();
        public List<AcademicEventDto> Events { get; set; } = new List<AcademicEventDto>();
        public List<HelpdeskTicketDto> Tickets { get; set; } = new List<HelpdeskTicketDto>();
        public HelpdeskTicketDetailDto SelectedTicketDetail { get; set; }

        public List<OutboxJobSummaryDto> OutboxJobs { get; set; } = new List<OutboxJobSummaryDto>();
        public List<NotificationTemplateDto> Templates { get; set; } = new List<NotificationTemplateDto>();
        public List<SmsSandboxMessageDto> SmsSandboxMessages { get; set; } = new List<SmsSandboxMessageDto>();

        public List<DepartmentDto> Departments { get; set; } = new List<DepartmentDto>();
        public List<ProgramDto> Programs { get; set; } = new List<ProgramDto>();
        public List<AcademicYearDto> AcademicYears { get; set; } = new List<AcademicYearDto>();
    }
}
