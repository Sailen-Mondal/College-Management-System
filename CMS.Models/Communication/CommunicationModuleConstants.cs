// Author: Anushka
// Date: 2026-12-03
// Purpose: Constants and domain enumerations for Notices, In-App Notifications, Academic Events, and Helpdesk Tickets (FR-COM-01..04).

namespace CMS.Models.Communication
{
    public static class NoticeCategories
    {
        public const string Academic = "Academic";
        public const string Examination = "Examination";
        public const string Fee = "Fee";
        public const string Event = "Event";
        public const string Holiday = "Holiday";
        public const string General = "General";
        public const string Urgent = "Urgent";

        public static readonly string[] All = { Academic, Examination, Fee, Event, Holiday, General, Urgent };
    }

    public static class NoticePriorities
    {
        public const string Normal = "Normal";
        public const string Important = "Important";
        public const string Urgent = "Urgent";

        public static readonly string[] All = { Normal, Important, Urgent };
    }

    public static class NoticeStatuses
    {
        public const string Draft = "Draft";
        public const string Published = "Published";
        public const string Archived = "Archived";

        public static readonly string[] All = { Draft, Published, Archived };
    }

    public static class AcademicEventTypes
    {
        public const string Academic = "Academic";
        public const string Examination = "Examination";
        public const string Cultural = "Cultural";
        public const string Technical = "Technical";
        public const string Sports = "Sports";
        public const string Workshop = "Workshop";
        public const string Holiday = "Holiday";
        public const string Convocation = "Convocation";
        public const string Other = "Other";

        public static readonly string[] All =
        {
            Academic, Examination, Cultural, Technical, Sports, Workshop, Holiday, Convocation, Other
        };
    }

    public static class AcademicEventStatuses
    {
        public const string Scheduled = "Scheduled";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Scheduled, Completed, Cancelled };
    }

    public static class HelpdeskCategories
    {
        public const string Academic = "Academic";
        public const string Examination = "Examination";
        public const string Fee = "Fee";
        public const string Hostel = "Hostel";
        public const string Transport = "Transport";
        public const string Library = "Library";
        public const string ITSupport = "ITSupport";
        public const string Grievance = "Grievance";
        public const string General = "General";

        public static readonly string[] All =
        {
            Academic, Examination, Fee, Hostel, Transport, Library, ITSupport, Grievance, General
        };
    }

    public static class HelpdeskPriorities
    {
        public const string Low = "Low";
        public const string Medium = "Medium";
        public const string High = "High";
        public const string Urgent = "Urgent";

        public static readonly string[] All = { Low, Medium, High, Urgent };
    }

    public static class HelpdeskStatuses
    {
        public const string Open = "Open";
        public const string InProgress = "InProgress";
        public const string AwaitingInfo = "AwaitingInfo";
        public const string Resolved = "Resolved";
        public const string Closed = "Closed";
        public const string Reopened = "Reopened";

        public static readonly string[] All = { Open, InProgress, AwaitingInfo, Resolved, Closed, Reopened };
    }

    public static class InAppNotificationCategories
    {
        public const string Notice = "Notice";
        public const string Event = "Event";
        public const string Helpdesk = "Helpdesk";
        public const string Attendance = "Attendance";
        public const string Exam = "Exam";
        public const string Fee = "Fee";
        public const string System = "System";

        public static readonly string[] All = { Notice, Event, Helpdesk, Attendance, Exam, Fee, System };
    }
}
