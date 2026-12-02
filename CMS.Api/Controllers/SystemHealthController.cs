// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Phase 0 system diagnostics controller exposing /api/v1/system/ping inside ApiEnvelope.

using CMS.Models.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers
{
    public sealed class SystemPingResponse
    {
        public string Service { get; set; } = "CMS.Api";

        public string Status { get; set; } = "Ok";

        public string Environment { get; set; } = string.Empty;

        public DateTimeOffset TimestampUtc { get; set; }
    }

    [ApiController]
    [Route("api/v1/system")]
    public sealed class SystemHealthController : ControllerBase
    {
        private readonly IHostEnvironment _environment;

        public SystemHealthController(IHostEnvironment environment)
        {
            ArgumentNullException.ThrowIfNull(environment);
            _environment = environment;
        }

        [HttpGet("ping")]
        [AllowAnonymous]
        public ActionResult<ApiEnvelope<SystemPingResponse>> Ping()
        {
            var correlationId = HttpContext.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var value)
                ? value?.ToString()
                : HttpContext.TraceIdentifier;

            var payload = new SystemPingResponse
            {
                Service = "CMS.Api",
                Status = "Ok",
                Environment = _environment.EnvironmentName,
                TimestampUtc = DateTimeOffset.UtcNow
            };

            return Ok(ApiEnvelope<SystemPingResponse>.Ok(payload, correlationId));
        }
    }
}
