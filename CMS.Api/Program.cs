// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Composition root for CMS.Api (.NET 10 Web API) wiring security, Serilog, Swagger, HealthChecks, and 14 modules.

using System.Text;
using System.Threading.RateLimiting;
using CMS.Api.Health;
using CMS.Api.Middleware;
using CMS.Api.Modules;
using CMS.Api.Security;
using CMS.Business.Common;
using CMS.DataAccess.Auth;
using CMS.DataAccess.Core;
using CMS.Models.Common;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

if (!builder.Environment.IsEnvironment("Testing"))
{
    builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: true);
}

builder.Host.UseSerilog((context, services, loggerConfiguration) =>
    loggerConfiguration
        .ReadFrom.Configuration(context.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext());

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserContext, CurrentUserContext>();

builder.Services.AddCmsDataAccess(builder.Configuration);
builder.Services.AddCmsBusinessCore();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "College Management System API",
        Version = "v1",
        Description = "REST API (/api/v1/) for CMS ERP & Portal"
    });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Enter JWT Bearer token."
    });

    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = new List<string>()
    });
});

var jwtSection = builder.Configuration.GetSection("Jwt");
var signingKey = jwtSection["SigningKey"];
var hasConfiguredKey = !string.IsNullOrWhiteSpace(signingKey)
    && !signingKey.StartsWith("REPLACE_", StringComparison.OrdinalIgnoreCase);

if (builder.Environment.IsProduction() && !hasConfiguredKey)
{
    throw new InvalidOperationException("Jwt:SigningKey must be configured in Production.");
}

// Keep a non-prod placeholder key only for local smoke tests while failing fast in Production.
var effectiveKey = hasConfiguredKey
    ? signingKey!
    : "CMS_Phase0_NonProd_Development_Signing_Key_Min_32_Bytes";

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtSection["Issuer"] ?? "CMS.Api",
            ValidAudience = jwtSection["Audience"] ?? "CMS.Web",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(effectiveKey)),
            ClockSkew = TimeSpan.FromSeconds(15)
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var sid = context.Principal?.FindFirst(SecurityConstants.OwinSessionIdClaim)?.Value;
                if (string.IsNullOrWhiteSpace(sid))
                {
                    return;
                }

                var authRepo = context.HttpContext.RequestServices.GetService<IAuthRepository>();
                if (authRepo == null)
                {
                    return;
                }

                try
                {
                    var session = await authRepo.GetSessionByIdAsync(sid, context.HttpContext.RequestAborted)
                        .ConfigureAwait(false);
                    if (session != null && (session.IsRevoked || session.RevokedAtUtc.HasValue))
                    {
                        context.Fail("Session has been revoked.");
                    }
                    else if (session == null && builder.Environment.IsProduction())
                    {
                        context.Fail("Active session not found.");
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch
                {
                    if (builder.Environment.IsProduction())
                    {
                        context.Fail("Unable to verify active session state.");
                    }
                }
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("RequireAdminStaff", policy =>
        policy.RequireRole(SecurityConstants.SUPER_ADMIN, SecurityConstants.PRINCIPAL, SecurityConstants.REGISTRAR));
});

var configuredCorsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? new[] { "https://localhost:44380", "http://localhost:54380" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("CmsWebOrigin", policy =>
        policy.WithOrigins(configuredCorsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials());
});

var authPermitLimit = builder.Environment.IsEnvironment("Testing") ? 500 : 20;
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = authPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));
});

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseReadinessHealthCheck>("database", tags: new[] { "ready" });

// Register all 14 isolated vertical modules.
builder.Services.AddAuthModule(builder.Configuration);
builder.Services.AddMasterDataModule(builder.Configuration);
builder.Services.AddAdmissionsModule(builder.Configuration);
builder.Services.AddStudentsModule(builder.Configuration);
builder.Services.AddFacultyModule(builder.Configuration);
builder.Services.AddTimetableModule(builder.Configuration);
builder.Services.AddAttendanceModule(builder.Configuration);
builder.Services.AddExamsModule(builder.Configuration);
builder.Services.AddFeesModule(builder.Configuration);
builder.Services.AddLibraryModule(builder.Configuration);
builder.Services.AddHostelTransportModule(builder.Configuration);
builder.Services.AddCommunicationModule(builder.Configuration);
builder.Services.AddPortalModule(builder.Configuration);
builder.Services.AddReportsModule(builder.Configuration);

var app = builder.Build();

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

if (!app.Environment.IsProduction())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "CMS API v1");
    });
}

if (app.Environment.IsProduction() || app.Environment.IsStaging())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

app.UseCors("CmsWebOrigin");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = static _ => false
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = static check => check.Tags.Contains("ready")
});

app.Run();

public partial class Program
{
}
