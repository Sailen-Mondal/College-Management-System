// Author: Anushka
// Date: 2026-12-03
// Purpose: ViewModel and input validation model for Module 03 Admissions public portal, scrutiny desk, merit generation, and analytics.

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using CMS.Models.Admissions;
using CMS.Models.MasterData;

namespace CMS.Web.Areas.Admissions.Models
{
    public sealed class AdmissionsApplicationInputModel
    {
        [Required(ErrorMessage = "Please select a program intake cycle.")]
        [Range(1, long.MaxValue, ErrorMessage = "Please select a program intake cycle.")]
        [Display(Name = "Program Intake Cycle")]
        public long? CycleId { get; set; }

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(150, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 150 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [StringLength(16)]
        [Display(Name = "Gender")]
        public string Gender { get; set; } = "Male";

        [Display(Name = "Person with Benchmark Disability (PwD)")]
        public bool IsPwD { get; set; }

        [Required(ErrorMessage = "Admission category is required.")]
        [StringLength(24)]
        [Display(Name = "Admission Category")]
        public string Category { get; set; } = "General";

        [Required(ErrorMessage = "Date of birth is required.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date of Birth")]
        public DateTime? DateOfBirth { get; set; }

        [StringLength(80, ErrorMessage = "City / Town must not exceed 80 characters.")]
        [Display(Name = "City / Town")]
        public string City { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email address is required.")]
        [StringLength(256, ErrorMessage = "Email address must not exceed 256 characters.")]
        [RegularExpression(@"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$", ErrorMessage = "Please enter a valid email address (e.g. applicant@example.com).")]
        [Display(Name = "Email Address")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mobile number is required.")]
        [StringLength(20, ErrorMessage = "Mobile number must not exceed 20 characters.")]
        [RegularExpression(@"^(?:\+91[\s\-]?)?[6-9]\d{9}$", ErrorMessage = "Please enter a valid 10-digit Indian mobile number (e.g. +919830011223).")]
        [Display(Name = "Mobile Number")]
        public string Mobile { get; set; } = string.Empty;

        [Required(ErrorMessage = "12th score percentage is required.")]
        [Range(0.0, 100.0, ErrorMessage = "12th score percentage must be between 0 and 100.")]
        [Display(Name = "12th Score (%)")]
        public decimal? TwelfthPercent { get; set; }

        [Required(ErrorMessage = "Entrance score is required.")]
        [Range(0.0, 9999.99, ErrorMessage = "Entrance score must be between 0 and 9999.99.")]
        [Display(Name = "Entrance Score")]
        public decimal? EntranceScore { get; set; }

        [StringLength(150)]
        public string GuardianName { get; set; } = string.Empty;

        [StringLength(20)]
        public string GuardianMobile { get; set; } = string.Empty;

        [StringLength(250)]
        public string AddressLine { get; set; } = string.Empty;

        [StringLength(80)]
        public string State { get; set; } = string.Empty;
    }

    public sealed class AdmissionsWorkspaceViewModel
    {
        public string ActiveTab { get; set; } = "scrutiny";
        public long? SelectedCycleId { get; set; }
        public string TrackNo { get; set; } = string.Empty;
        public string TrackMobile { get; set; } = string.Empty;
        public string StatusMessage { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool ApiConnected { get; set; }
        public AdmissionsApplicationInputModel ApplicationForm { get; set; } = new AdmissionsApplicationInputModel();
        public List<AcademicYearDto> AcademicYears { get; set; } = new List<AcademicYearDto>();
        public List<ProgramDto> Programs { get; set; } = new List<ProgramDto>();
        public List<AdmissionCycleDto> Cycles { get; set; } = new List<AdmissionCycleDto>();
        public List<AdmissionApplicationDto> Applications { get; set; } = new List<AdmissionApplicationDto>();
        public AdmissionApplicationDto TrackedApplication { get; set; }
        public List<AdmissionAnalyticsItemDto> Analytics { get; set; } = new List<AdmissionAnalyticsItemDto>();
    }
}
