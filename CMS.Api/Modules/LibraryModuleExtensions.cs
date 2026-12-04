// Author: Anushka
// Date: 2026-12-03
// Purpose: DI module registration hook for Library (PRD Section 7.10).

using CMS.Api.Controllers.Library;
using CMS.Business.Library;
using CMS.DataAccess.Library;
using CMS.Models.Library;
using FluentValidation;

namespace CMS.Api.Modules
{
    public static class LibraryModuleExtensions
    {
        public static IServiceCollection AddLibraryModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;

            services.AddScoped<ILibraryRepository, SqlLibraryRepository>();
            services.AddScoped<ILibraryService, LibraryService>();
            services.AddScoped<IValidator<UpsertBookRequest>, UpsertBookValidator>();
            services.AddScoped<IValidator<UpsertBookCopyRequest>, UpsertBookCopyValidator>();
            services.AddScoped<IValidator<UpsertBorrowingPolicyRequest>, UpsertBorrowingPolicyValidator>();
            services.AddScoped<IValidator<UpsertLibraryMemberRequest>, UpsertLibraryMemberValidator>();
            services.AddScoped<IValidator<IssueBookRequest>, IssueBookValidator>();
            services.AddScoped<IValidator<CreateReservationRequest>, CreateReservationValidator>();
            return services;
        }
    }
}
