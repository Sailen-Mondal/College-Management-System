// Author: Anushka
// Date: 2026-12-03
// Purpose: DI module registration hook for Hostel & Transport (PRD Section 7.11).

using CMS.Api.Controllers.HostelTransport;
using CMS.Business.HostelTransport;
using CMS.DataAccess.HostelTransport;
using CMS.Models.HostelTransport;
using FluentValidation;

namespace CMS.Api.Modules
{
    public static class HostelTransportModuleExtensions
    {
        public static IServiceCollection AddHostelTransportModule(
            this IServiceCollection services,
            IConfiguration? configuration = null)
        {
            ArgumentNullException.ThrowIfNull(services);
            _ = configuration;

            services.AddScoped<IHostelTransportRepository, SqlHostelTransportRepository>();
            services.AddScoped<IHostelTransportService, HostelTransportService>();
            services.AddScoped<IValidator<UpsertHostelRequest>, UpsertHostelValidator>();
            services.AddScoped<IValidator<UpsertHostelRoomRequest>, UpsertHostelRoomValidator>();
            services.AddScoped<IValidator<UpsertTransportRouteRequest>, UpsertTransportRouteValidator>();
            services.AddScoped<IValidator<UpsertTransportStopRequest>, UpsertTransportStopValidator>();
            services.AddScoped<IValidator<UpsertTransportVehicleRequest>, UpsertTransportVehicleValidator>();
            services.AddScoped<IValidator<AllocateHostelBedRequest>, AllocateHostelBedValidator>();
            services.AddScoped<IValidator<GenerateHostelChargesRequest>, GenerateHostelChargesValidator>();
            services.AddScoped<IValidator<AssignTransportPassRequest>, AssignTransportPassValidator>();
            return services;
        }
    }
}
