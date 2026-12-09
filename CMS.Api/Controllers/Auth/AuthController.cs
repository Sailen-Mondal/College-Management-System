// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Authentication, 2FA OTP, token refresh, password lifecycle, session, and RBAC menu controller.

using System.Security.Claims;
using CMS.Business.Auth;
using CMS.Business.Common;
using CMS.Models.Auth;
using CMS.Models.Common;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace CMS.Api.Controllers.Auth
{
    [ApiController]
    [Route("api/v1/auth")]
    public sealed class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;
        private readonly ICurrentUserContext _currentUser;
        private readonly IServiceProvider _serviceProvider;

        public AuthController(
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

        [HttpPost("login")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult<ApiEnvelope<AuthSessionResponseDto>>> Login(
            [FromBody] LoginRequestDto request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var response = await _authService.LoginAsync(
                    request,
                    GetClientIp(),
                    GetUserAgent(),
                    cancellationToken).ConfigureAwait(false);

                return Ok(ApiEnvelope<AuthSessionResponseDto>.Ok(response, GetCorrelationId()));
            }
            catch (AuthFailureException ex)
            {
                return ToFailureResult<AuthSessionResponseDto>(ex);
            }
        }

        [HttpPost("verify-otp")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult<ApiEnvelope<AuthSessionResponseDto>>> VerifyOtp(
            [FromBody] VerifyTwoFactorRequestDto request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var response = await _authService.VerifyTwoFactorAsync(
                    request,
                    GetClientIp(),
                    GetUserAgent(),
                    cancellationToken).ConfigureAwait(false);

                return Ok(ApiEnvelope<AuthSessionResponseDto>.Ok(response, GetCorrelationId()));
            }
            catch (AuthFailureException ex)
            {
                return ToFailureResult<AuthSessionResponseDto>(ex);
            }
        }

        [HttpPost("refresh")]
        [AllowAnonymous]
        [EnableRateLimiting("auth")]
        public async Task<ActionResult<ApiEnvelope<AuthSessionResponseDto>>> Refresh(
            [FromBody] RefreshTokenRequestDto request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var response = await _authService.RefreshTokenAsync(
                    request,
                    GetClientIp(),
                    cancellationToken).ConfigureAwait(false);

                return Ok(ApiEnvelope<AuthSessionResponseDto>.Ok(response, GetCorrelationId()));
            }
            catch (AuthFailureException ex)
            {
                return ToFailureResult<AuthSessionResponseDto>(ex);
            }
        }

        [HttpPost("logout")]
        [Authorize]
        public async Task<ActionResult<ApiEnvelope<bool>>> Logout(
            [FromBody] LogoutRequestDto? request,
            CancellationToken cancellationToken)
        {
            var actorUserId = _currentUser.UserId;
            if (!_currentUser.IsAuthenticated || !actorUserId.HasValue)
            {
                return Unauthorized(ApiEnvelope<bool>.Fail("Unauthorized", StatusCodes.Status401Unauthorized, "Authentication required.", GetCorrelationId(), Request.Path.Value));
            }

            var currentSessionId = GetCurrentSessionId();
            var targetSessionId = !string.IsNullOrWhiteSpace(request?.SessionId)
                ? request.SessionId.Trim()
                : currentSessionId;

            if (!string.IsNullOrWhiteSpace(targetSessionId)
                && !string.Equals(targetSessionId, currentSessionId, StringComparison.Ordinal))
            {
                await _authService.RevokeSessionAsync(
                    actorUserId.Value,
                    IsUserManager(),
                    targetSessionId,
                    GetClientIp(),
                    cancellationToken).ConfigureAwait(false);
            }
            else
            {
                await _authService.LogoutAsync(
                    targetSessionId,
                    actorUserId,
                    GetClientIp(),
                    cancellationToken).ConfigureAwait(false);
            }

            return Ok(ApiEnvelope<bool>.Ok(true, GetCorrelationId()));
        }

        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<ActionResult<ApiEnvelope<ForgotPasswordResponseDto>>> ForgotPassword(
            [FromBody] ForgotPasswordRequestDto request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                var response = await _authService.ForgotPasswordAsync(
                    request,
                    GetClientIp(),
                    cancellationToken).ConfigureAwait(false);

                return Ok(ApiEnvelope<ForgotPasswordResponseDto>.Ok(response, GetCorrelationId()));
            }
            catch (AuthFailureException ex)
            {
                return ToFailureResult<ForgotPasswordResponseDto>(ex);
            }
        }

        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<ActionResult<ApiEnvelope<bool>>> ResetPassword(
            [FromBody] ResetPasswordRequestDto request,
            CancellationToken cancellationToken)
        {
            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                await _authService.ResetPasswordAsync(
                    request,
                    GetClientIp(),
                    cancellationToken).ConfigureAwait(false);

                return Ok(ApiEnvelope<bool>.Ok(true, GetCorrelationId()));
            }
            catch (AuthFailureException ex)
            {
                return ToFailureResult<bool>(ex);
            }
        }

        [HttpPost("change-password")]
        [Authorize]
        public async Task<ActionResult<ApiEnvelope<bool>>> ChangePassword(
            [FromBody] ChangePasswordRequestDto request,
            CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Unauthorized(ApiEnvelope<bool>.Fail("Unauthorized", StatusCodes.Status401Unauthorized, "Authentication required.", GetCorrelationId(), Request.Path.Value));
            }

            await ValidateAsync(request, cancellationToken).ConfigureAwait(false);
            try
            {
                await _authService.ChangePasswordAsync(
                    _currentUser.UserId.Value,
                    request,
                    GetClientIp(),
                    cancellationToken).ConfigureAwait(false);

                return Ok(ApiEnvelope<bool>.Ok(true, GetCorrelationId()));
            }
            catch (AuthFailureException ex)
            {
                return ToFailureResult<bool>(ex);
            }
        }

        [HttpGet("me/menu")]
        [Authorize]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<MenuItemDto>>>> GetMyMenu(CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Unauthorized(ApiEnvelope<IReadOnlyList<MenuItemDto>>.Fail("Unauthorized", StatusCodes.Status401Unauthorized, "Authentication required.", GetCorrelationId(), Request.Path.Value));
            }

            var menu = await _authService.GetMenuForUserAsync(_currentUser.UserId.Value, cancellationToken).ConfigureAwait(false);
            return Ok(ApiEnvelope<IReadOnlyList<MenuItemDto>>.Ok(menu, GetCorrelationId()));
        }

        [HttpGet("sessions")]
        [Authorize]
        public async Task<ActionResult<ApiEnvelope<IReadOnlyList<UserSessionDto>>>> GetSessions(CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Unauthorized(ApiEnvelope<IReadOnlyList<UserSessionDto>>.Fail("Unauthorized", StatusCodes.Status401Unauthorized, "Authentication required.", GetCorrelationId(), Request.Path.Value));
            }

            var sessions = await _authService.ListUserSessionsAsync(
                _currentUser.UserId.Value,
                GetCurrentSessionId(),
                cancellationToken).ConfigureAwait(false);

            return Ok(ApiEnvelope<IReadOnlyList<UserSessionDto>>.Ok(sessions, GetCorrelationId()));
        }

        [HttpDelete("sessions/{sessionId}")]
        [Authorize]
        public async Task<ActionResult<ApiEnvelope<bool>>> RevokeSession(
            string sessionId,
            CancellationToken cancellationToken)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Unauthorized(ApiEnvelope<bool>.Fail("Unauthorized", StatusCodes.Status401Unauthorized, "Authentication required.", GetCorrelationId(), Request.Path.Value));
            }

            await _authService.RevokeSessionAsync(
                _currentUser.UserId.Value,
                IsUserManager(),
                sessionId,
                GetClientIp(),
                cancellationToken).ConfigureAwait(false);

            return Ok(ApiEnvelope<bool>.Ok(true, GetCorrelationId()));
        }

        [HttpPost("sessions/revoke-all")]
        [Authorize]
        public async Task<ActionResult<ApiEnvelope<int>>> RevokeAllSessions(
            [FromQuery] bool keepCurrent = false,
            CancellationToken cancellationToken = default)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Unauthorized(ApiEnvelope<int>.Fail("Unauthorized", StatusCodes.Status401Unauthorized, "Authentication required.", GetCorrelationId(), Request.Path.Value));
            }

            var exceptSessionId = keepCurrent ? GetCurrentSessionId() : null;
            var revoked = await _authService.RevokeAllSessionsAsync(
                _currentUser.UserId.Value,
                exceptSessionId,
                GetClientIp(),
                cancellationToken).ConfigureAwait(false);

            return Ok(ApiEnvelope<int>.Ok(revoked, GetCorrelationId()));
        }

        [HttpGet("login-history")]
        [Authorize]
        public async Task<ActionResult<ApiEnvelope<PagedResult<LoginHistoryDto>>>> GetLoginHistory(
            [FromQuery] long? userId = null,
            [FromQuery] int pageNumber = 1,
            [FromQuery] int pageSize = 25,
            CancellationToken cancellationToken = default)
        {
            if (!_currentUser.IsAuthenticated || !_currentUser.UserId.HasValue)
            {
                return Unauthorized(ApiEnvelope<PagedResult<LoginHistoryDto>>.Fail("Unauthorized", StatusCodes.Status401Unauthorized, "Authentication required.", GetCorrelationId(), Request.Path.Value));
            }

            var result = await _authService.ListLoginHistoryAsync(
                userId,
                _currentUser.UserId.Value,
                IsUserManager(),
                pageNumber,
                pageSize,
                cancellationToken).ConfigureAwait(false);

            return Ok(ApiEnvelope<PagedResult<LoginHistoryDto>>.Ok(result, GetCorrelationId()));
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

        private string? GetCurrentSessionId()
        {
            return User.FindFirstValue(SecurityConstants.OwinSessionIdClaim);
        }

        private bool IsUserManager()
        {
            return _currentUser.HasAnyRole(
                SecurityConstants.SUPER_ADMIN,
                SecurityConstants.PRINCIPAL,
                SecurityConstants.REGISTRAR);
        }

        private string? GetClientIp()
        {
            return _currentUser.IpAddress ?? HttpContext.Connection.RemoteIpAddress?.ToString();
        }

        private string? GetUserAgent()
        {
            var ua = Request.Headers.UserAgent.ToString();
            if (string.IsNullOrWhiteSpace(ua))
            {
                return null;
            }

            return ua.Length <= 256 ? ua : ua[..256];
        }

        private string GetCorrelationId()
        {
            return HttpContext.Items.TryGetValue(SecurityConstants.CorrelationIdHeader, out var value)
                ? value?.ToString() ?? HttpContext.TraceIdentifier
                : HttpContext.TraceIdentifier;
        }
    }
}
