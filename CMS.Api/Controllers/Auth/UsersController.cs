// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Admin user and RBAC role management controller under /api/v1/auth/users and /api/v1/auth/roles.

using CMS.Business.Auth;
using CMS.Business.Common;
using CMS.Models.Auth;
using CMS.Models.Common;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CMS.Api.Controllers.Auth
{
    [ApiController]
    [Authorize(Policy = "RequireUserViewer")]
    [Route("api/v1/auth")]
    public sealed class UsersController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ICurrentUserContext _currentUser;
        private readonly IServiceProvider _serviceProvider;

        public UsersController(
            IAuthService authService,
            ICurrentUserContext currentUser,
            IServiceProvider serviceProvider)
        {
            ArgumentNullException.ThrowIfNull(authService);
            ArgumentNullException.ThrowIfNull(currentUser);
            ArgumentNullException.ThrowIfNull(serviceProvider);

            _authService = authService;
            _currentUser = currentUser;
            _serviceProvider = serviceProvider;
        }

        [HttpGet("users")]
        public async Task<ActionResult<ApiEnvelope<PagedResult<UserSummaryDto>>>> ListUsers(
            [FromQuery] UserSearchRequestDto request,
            CancellationToken cancellationToken)
        {
            var result = await _authService.ListUsersAsync(request, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<PagedResult<UserSummaryDto>>.Ok(result, GetCorrelationId()));
        }

        [HttpGet("users/{id:long}")]
        public async Task<ActionResult<ApiEnvelope<UserSummaryDto>>> GetUser(
            long id,
            CancellationToken cancellationToken)
        {
            var user = await _authService.GetUserByIdAsync(id, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<UserSummaryDto>.Ok(user, GetCorrelationId()));
        }

        [HttpPost("users")]
        [Authorize(Policy = "RequireUserManager")]
        public async Task<ActionResult<ApiEnvelope<long>>> UpsertUser(
            [FromBody] UpsertUserRequestDto request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);

            if (request.RoleCodes.Any(r => string.Equals(r?.Trim(), SecurityConstants.SUPER_ADMIN, StringComparison.OrdinalIgnoreCase))
                && !_currentUser.IsInRole(SecurityConstants.SUPER_ADMIN))
            {
                return StatusCode(
                    StatusCodes.Status403Forbidden,
                    ApiEnvelope<long>.Fail(
                        "Forbidden",
                        StatusCodes.Status403Forbidden,
                        "Only SUPER_ADMIN may assign the SUPER_ADMIN role.",
                        GetCorrelationId(),
                        Request.Path.Value));
            }

            try
            {
                var actorId = _currentUser.UserId ?? 0;
                var userId = await _authService.UpsertUserAsync(request, actorId, GetClientIp(), cancellationToken)
                    .ConfigureAwait(false);

                return Ok(ApiEnvelope<long>.Ok(userId, GetCorrelationId()));
            }
            catch (AuthFailureException ex)
            {
                return ToFailureResult<long>(ex);
            }
        }

        [HttpPatch("users/{id:long}/status")]
        [Authorize(Policy = "RequireUserManager")]
        public async Task<ActionResult<ApiEnvelope<bool>>> SetUserStatus(
            long id,
            [FromBody] SetUserStatusRequestDto request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);

            var actorId = _currentUser.UserId ?? 0;
            await _authService.SetUserStatusAsync(id, request, actorId, GetClientIp(), cancellationToken)
                .ConfigureAwait(false);

            return Ok(ApiEnvelope<bool>.Ok(true, GetCorrelationId()));
        }

        [HttpPost("users/{id:long}/reset-password")]
        [Authorize(Policy = "RequireUserManager")]
        public async Task<ActionResult<ApiEnvelope<AdminResetPasswordResponseDto>>> AdminResetPassword(
            long id,
            [FromBody] AdminResetPasswordRequestDto request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var actorId = _currentUser.UserId ?? 0;
                var result = await _authService.AdminResetPasswordAsync(id, request, actorId, GetClientIp(), cancellationToken)
                    .ConfigureAwait(false);

                return Ok(ApiEnvelope<AdminResetPasswordResponseDto>.Ok(result, GetCorrelationId()));
            }
            catch (AuthFailureException ex)
            {
                return ToFailureResult<AdminResetPasswordResponseDto>(ex);
            }
        }

        [HttpGet("roles")]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<RoleSummaryDto>>>> ListRoles(CancellationToken cancellationToken)
        {
            var roles = await _authService.ListRolesAsync(cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<RoleSummaryDto>>.Ok(roles, GetCorrelationId()));
        }

        private async Task ValidateAsync<T>(T model, CancellationToken cancellationToken)
        {
            var validator = _serviceProvider.GetService<IValidator<T>>();
            if (validator != null)
            {
                await validator.ValidateAndThrowAsync(model, cancellationToken).ConfigureAwait(false);
            }
        }

        private ActionResult<ApiEnvelope<T>> ToFailureResult<T>(AuthFailureException ex)
        {
            var problem = new ProblemDetailsDto
            {
                Type = $"https://httpstatuses.com/{ex.StatusCode}",
                Title = ex.Title,
                Status = ex.StatusCode,
                Detail = ex.Message,
                Instance = HttpContext.Request.Path.Value,
                Errors = ex.Errors is null
                    ? new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
                    : new Dictionary<string, string[]>(ex.Errors, StringComparer.OrdinalIgnoreCase)
            };

            return StatusCode(ex.StatusCode, ApiEnvelope<T>.Fail(problem, GetCorrelationId()));
        }

        private string? GetClientIp()
        {
            return _currentUser.IpAddress ?? HttpContext.Connection.RemoteIpAddress?.ToString();
        }

        private string GetCorrelationId()
        {
            return HttpContext.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var value)
                ? value?.ToString() ?? HttpContext.TraceIdentifier
                : HttpContext.TraceIdentifier;
        }
    }
}
