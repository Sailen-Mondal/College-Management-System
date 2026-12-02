// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Shared security, HTTP correlation, OWIN session, and RBAC role constants.

namespace CMS.Models.Common
{
    public static class SecurityConstants
    {
        public const string CorrelationIdHeader = "X-Correlation-ID";

        public const string OwinSessionIdClaim = "cms_sid";

        public const string ApiClientName = "CmsApiClient";

        // 11 canonical RBAC role codes matching PRD Section 3 and auth.Roles seed data.
        public const string SUPER_ADMIN = "SUPER_ADMIN";
        public const string PRINCIPAL = "PRINCIPAL";
        public const string REGISTRAR = "REGISTRAR";
        public const string HOD = "HOD";
        public const string FACULTY = "FACULTY";
        public const string EXAM_CONTROLLER = "EXAM_CONTROLLER";
        public const string ACCOUNTANT = "ACCOUNTANT";
        public const string LIBRARIAN = "LIBRARIAN";
        public const string WARDEN = "WARDEN";
        public const string STUDENT = "STUDENT";
        public const string PARENT = "PARENT";

        public static class Roles
        {
            public const string SUPER_ADMIN = SecurityConstants.SUPER_ADMIN;
            public const string PRINCIPAL = SecurityConstants.PRINCIPAL;
            public const string REGISTRAR = SecurityConstants.REGISTRAR;
            public const string HOD = SecurityConstants.HOD;
            public const string FACULTY = SecurityConstants.FACULTY;
            public const string EXAM_CONTROLLER = SecurityConstants.EXAM_CONTROLLER;
            public const string ACCOUNTANT = SecurityConstants.ACCOUNTANT;
            public const string LIBRARIAN = SecurityConstants.LIBRARIAN;
            public const string WARDEN = SecurityConstants.WARDEN;
            public const string STUDENT = SecurityConstants.STUDENT;
            public const string PARENT = SecurityConstants.PARENT;

            public static readonly string[] All =
            {
                SUPER_ADMIN,
                PRINCIPAL,
                REGISTRAR,
                HOD,
                FACULTY,
                EXAM_CONTROLLER,
                ACCOUNTANT,
                LIBRARIAN,
                WARDEN,
                STUDENT,
                PARENT
            };
        }
    }
}
