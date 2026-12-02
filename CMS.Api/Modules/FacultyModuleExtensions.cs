// Author: Anushka
// Date: 2026-12-02
// Purpose: DI module registration hook and RBAC policies for Module 05 Faculty & Staff Management (PRD Section 7.5).

using CMS.Api.Controllers.Faculty;
using CMS.Business.Faculty;
using CMS.DataAccess.Faculty;
using CMS.Models.Common;
using CMS.Models.Faculty;
using FluentValidation;

namespace CMS.Api.Modules
{
    public static class FacultyModuleExtensions
    {
        public static IServiceCollection AddFacultyModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;

            services.AddScoped<IFacultyRepository, SqlFacultyRepository>();
            services.AddScoped<IFacultyService, FacultyService>();

            services.AddScoped<IValidator<UpsertFacultyProfileRequest>, UpsertFacultyProfileValidator>();
            services.AddScoped<IValidator<UpsertSubjectAllocationRequest>, UpsertSubjectAllocationValidator>();
            services.AddScoped<IValidator<UpsertLeaveTypeRequest>, UpsertLeaveTypeValidator>();
            services.AddScoped<IValidator<UpsertLeaveBalanceRequest>, UpsertLeaveBalanceValidator>();
            services.AddScoped<IValidator<ApplyFacultyLeaveRequest>, ApplyFacultyLeaveValidator>();
            services.AddScoped<IValidator<ReviewFacultyLeaveRequest>, ReviewFacultyLeaveValidator>();
            services.AddScoped<IValidator<SubmitFacultyFeedbackRequest>, SubmitFacultyFeedbackValidator>();

            services.AddAuthorization(options =>
            {
                options.AddPolicy("RequireFacultyStaffRead", policy =>
                    policy.RequireRole(
                        SecurityConstants.SUPER_ADMIN,
                        SecurityConstants.PRINCIPAL,
                        SecurityConstants.REGISTRAR,
                        SecurityConstants.ACCOUNTANT,
                        SecurityConstants.HOD,
                        SecurityConstants.FACULTY));

                options.AddPolicy("RequireHodOrAdmin", policy =>
                    policy.RequireRole(
                        SecurityConstants.SUPER_ADMIN,
                        SecurityConstants.PRINCIPAL,
                        SecurityConstants.REGISTRAR,
                        SecurityConstants.HOD));

                options.AddPolicy("RequireLeaveApplicant", policy =>
                    policy.RequireRole(
                        SecurityConstants.SUPER_ADMIN,
                        SecurityConstants.PRINCIPAL,
                        SecurityConstants.REGISTRAR,
                        SecurityConstants.HOD,
                        SecurityConstants.FACULTY));

                options.AddPolicy("RequireLeaveApprover", policy =>
                    policy.RequireRole(
                        SecurityConstants.SUPER_ADMIN,
                        SecurityConstants.PRINCIPAL,
                        SecurityConstants.REGISTRAR,
                        SecurityConstants.HOD));

                options.AddPolicy("RequirePayrollAccess", policy =>
                    policy.RequireRole(
                        SecurityConstants.SUPER_ADMIN,
                        SecurityConstants.PRINCIPAL,
                        SecurityConstants.REGISTRAR,
                        SecurityConstants.ACCOUNTANT,
                        SecurityConstants.HOD));

                options.AddPolicy("RequireStudentFeedbackSubmit", policy =>
                    policy.RequireRole(SecurityConstants.STUDENT));

                options.AddPolicy("RequireFeedbackSummaryAccess", policy =>
                    policy.RequireRole(
                        SecurityConstants.SUPER_ADMIN,
                        SecurityConstants.PRINCIPAL,
                        SecurityConstants.REGISTRAR,
                        SecurityConstants.HOD,
                        SecurityConstants.FACULTY));
            });

            return services;
        }
    }
}
