// Author: Anushka
// Date: 2026-12-08
// Purpose: Shared validation and normalization rules for Module 03 Admissions requests.

using System.Globalization;
using System.Net.Mail;
using System.Text.RegularExpressions;
using CMS.Models.Admissions;

namespace CMS.Business.Admissions
{
    public static class AdmissionsValidationRules
    {
        private static readonly Regex EmailRegex = new(
            @"^[^\s@]+@[^\s@]+\.[^\s@]{2,}$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        private static readonly Regex IndianMobileRegex = new(
            @"^(?:\+91[\s\-]?)?[6-9]\d{9}$",
            RegexOptions.Compiled | RegexOptions.CultureInvariant);

        public static readonly DateTime MinDateOfBirth = new(1940, 1, 1);

        public static DateTime GetMaxDateOfBirth() => DateTime.UtcNow.Date.AddYears(-14);

        public static bool IsValidEmail(string? email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                return false;
            }

            string trimmed = email.Trim();
            if (trimmed.Length > 256 || !EmailRegex.IsMatch(trimmed))
            {
                return false;
            }

            int atIndex = trimmed.IndexOf('@');
            if (atIndex <= 0 || atIndex >= trimmed.Length - 1)
            {
                return false;
            }

            string localPart = trimmed[..atIndex];
            string domainPart = trimmed[(atIndex + 1)..];
            if (localPart.StartsWith('.') || localPart.EndsWith('.') || localPart.Contains("..", StringComparison.Ordinal))
            {
                return false;
            }

            if (domainPart.StartsWith('.') || domainPart.EndsWith('.') || domainPart.Contains("..", StringComparison.Ordinal))
            {
                return false;
            }

            try
            {
                MailAddress parsed = new(trimmed);
                return string.Equals(parsed.Address, trimmed, StringComparison.OrdinalIgnoreCase);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public static bool IsValidMobile(string? mobile)
        {
            if (string.IsNullOrWhiteSpace(mobile))
            {
                return false;
            }

            string trimmed = mobile.Trim();
            return trimmed.Length <= 20 && IndianMobileRegex.IsMatch(trimmed);
        }

        public static string NormalizeMobile(string mobile)
        {
            string trimmed = mobile.Trim();
            if (!IndianMobileRegex.IsMatch(trimmed))
            {
                return trimmed;
            }

            string digits = Regex.Replace(trimmed, @"\D", string.Empty);
            if (digits.Length == 12 && digits.StartsWith("91", StringComparison.Ordinal))
            {
                return "+" + digits;
            }

            return digits.Length == 10 ? "+91" + digits : trimmed;
        }

        public static bool IsValidDateOfBirth(DateTime dob)
        {
            DateTime date = dob.Date;
            return date >= MinDateOfBirth && date <= GetMaxDateOfBirth();
        }

        public static void NormalizeAndValidateSubmitRequest(SubmitApplicationRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            request.FullName = (request.FullName ?? string.Empty).Trim();
            request.Email = (request.Email ?? string.Empty).Trim();
            request.Mobile = (request.Mobile ?? string.Empty).Trim();
            request.Category = string.IsNullOrWhiteSpace(request.Category) ? "General" : request.Category.Trim();
            request.Gender = string.IsNullOrWhiteSpace(request.Gender) ? "Male" : request.Gender.Trim();
            request.City = string.IsNullOrWhiteSpace(request.City) ? null : request.City.Trim();
            request.State = string.IsNullOrWhiteSpace(request.State) ? null : request.State.Trim();
            request.AddressLine = string.IsNullOrWhiteSpace(request.AddressLine) ? null : request.AddressLine.Trim();
            request.GuardianName = string.IsNullOrWhiteSpace(request.GuardianName) ? null : request.GuardianName.Trim();
            request.GuardianMobile = string.IsNullOrWhiteSpace(request.GuardianMobile) ? null : request.GuardianMobile.Trim();

            if (request.CycleId <= 0)
            {
                throw new ArgumentException("Please select a valid admission cycle.", nameof(request));
            }

            if (request.FullName.Length < 2 || request.FullName.Length > 150)
            {
                throw new ArgumentException("Full name must be between 2 and 150 characters.", nameof(request));
            }

            if (!IsValidDateOfBirth(request.DateOfBirth))
            {
                throw new ArgumentException(
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "Date of birth must be between {0:dd-MMM-yyyy} and {1:dd-MMM-yyyy}.",
                        MinDateOfBirth,
                        GetMaxDateOfBirth()),
                    nameof(request));
            }

            if (!AdmissionsConstants.Categories.Contains(request.Category, StringComparer.OrdinalIgnoreCase))
            {
                throw new ArgumentException("Invalid admission category.", nameof(request));
            }

            if (!IsValidEmail(request.Email))
            {
                throw new ArgumentException("Please enter a valid email address (e.g. applicant@example.com).", nameof(request));
            }

            if (!IsValidMobile(request.Mobile))
            {
                throw new ArgumentException("Please enter a valid 10-digit Indian mobile number (e.g. +919830011223).", nameof(request));
            }

            request.Mobile = NormalizeMobile(request.Mobile);

            if (request.GuardianMobile != null)
            {
                if (!IsValidMobile(request.GuardianMobile))
                {
                    throw new ArgumentException("Please enter a valid 10-digit guardian mobile number.", nameof(request));
                }

                request.GuardianMobile = NormalizeMobile(request.GuardianMobile);
            }

            if (request.City != null && request.City.Length > 80)
            {
                throw new ArgumentException("City must not exceed 80 characters.", nameof(request));
            }

            if (request.TwelfthPercent < 0m || request.TwelfthPercent > 100m)
            {
                throw new ArgumentException("12th score percentage must be between 0 and 100.", nameof(request));
            }

            if (request.EntranceScore < 0m || request.EntranceScore > 9999.99m)
            {
                throw new ArgumentException("Entrance score must be between 0 and 9999.99.", nameof(request));
            }
        }
    }
}
