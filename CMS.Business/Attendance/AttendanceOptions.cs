// Author: Anushka
// Date: 2026-12-03
// Purpose: Configuration options for attendance edit window, 75% shortage threshold, 168h alert cooldown, and 60s biometric debounce.

namespace CMS.Business.Attendance
{
    public sealed class AttendanceOptions
    {
        public const string SectionName = "Attendance";

        public int EditWindowHours { get; set; } = 24;

        public decimal ShortageThresholdPercent { get; set; } = 75.00m;

        public int AlertCooldownHours { get; set; } = 168;

        public int BiometricDebounceSeconds { get; set; } = 60;
    }
}
