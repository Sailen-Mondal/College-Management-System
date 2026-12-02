// Author: Anushka
// Date: 2026-12-02
// Purpose: Configuration options for Brevo/SMTP email delivery and In-App SMS Sandbox / DLT settings.

namespace CMS.Business.Communication
{
    public sealed class NotificationOptions
    {
        public const string SectionName = "Notifications";

        public SmtpChannelOptions Smtp { get; set; } = new SmtpChannelOptions();

        public SmsChannelOptions Sms { get; set; } = new SmsChannelOptions();
    }

    public sealed class SmtpChannelOptions
    {
        public bool Enabled { get; set; }
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; } = 587;
        public bool UseSsl { get; set; } = true;
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromAddress { get; set; } = "noreply@vitmkolkata.edu.in";
        public string FromDisplayName { get; set; } = "CMS Notification Desk";
    }

    public sealed class SmsChannelOptions
    {
        public string Provider { get; set; } = "Sandbox";
        public string SenderId { get; set; } = "VITMCMS";
    }
}
