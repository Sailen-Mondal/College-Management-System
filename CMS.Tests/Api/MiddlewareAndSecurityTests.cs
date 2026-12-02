// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Unit tests for GlobalExceptionMiddleware RFC 7807 ApiEnvelope formatting and CurrentUserContext claims.

using System.Security.Claims;
using System.Text.Json;
using CMS.Api.Middleware;
using CMS.Api.Security;
using CMS.Models.Common;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace CMS.Tests.Api
{
    public sealed class MiddlewareAndSecurityTests
    {
        private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

        [Fact]
        public async Task GlobalExceptionMiddleware_MapsValidationExceptionTo400ApiEnvelope()
        {
            var envMock = new Mock<IHostEnvironment>();
            envMock.SetupGet(e => e.EnvironmentName).Returns(Environments.Production);

            RequestDelegate next = _ => throw new ValidationException(new[]
            {
                new ValidationFailure("Email", "Email address is invalid.")
            });

            var middleware = new GlobalExceptionMiddleware(
                next,
                NullLogger<GlobalExceptionMiddleware>.Instance,
                envMock.Object);

            var context = new DefaultHttpContext();
            context.Request.Path = "/api/v1/auth/login";
            context.Items[SecurityConstants.CorrelationIdHeader] = "corr-val-001";
            context.Response.Body = new MemoryStream();

            await middleware.InvokeAsync(context);

            Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
            context.Response.Body.Seek(0, SeekOrigin.Begin);

            var envelope = await JsonSerializer.DeserializeAsync<ApiEnvelope<object>>(context.Response.Body, JsonOptions);
            Assert.NotNull(envelope);
            Assert.False(envelope.Success);
            Assert.Equal("corr-val-001", envelope.CorrelationId);
            Assert.NotNull(envelope.Error);
            Assert.Equal(400, envelope.Error.Status);
            Assert.True(envelope.Error.Errors.ContainsKey("email"));
        }

        [Fact]
        public async Task GlobalExceptionMiddleware_HidesInternalDetailsInProduction()
        {
            var envMock = new Mock<IHostEnvironment>();
            envMock.SetupGet(e => e.EnvironmentName).Returns(Environments.Production);

            RequestDelegate next = _ => throw new InvalidOperationException("Sensitive internal DB string leak");

            var middleware = new GlobalExceptionMiddleware(
                next,
                NullLogger<GlobalExceptionMiddleware>.Instance,
                envMock.Object);

            var context = new DefaultHttpContext();
            context.Items[SecurityConstants.CorrelationIdHeader] = "corr-500-prod";
            context.Response.Body = new MemoryStream();

            await middleware.InvokeAsync(context);

            Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
            context.Response.Body.Seek(0, SeekOrigin.Begin);

            var bodyText = await new StreamReader(context.Response.Body).ReadToEndAsync();
            Assert.DoesNotContain("Sensitive internal DB string leak", bodyText, StringComparison.Ordinal);
        }

        [Fact]
        public void CurrentUserContext_ExtractsClaimsAndOwnershipIdentifiers()
        {
            var identity = new ClaimsIdentity(
                new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, "1042"),
                    new Claim(ClaimTypes.Name, "anushka.das"),
                    new Claim(ClaimTypes.Role, SecurityConstants.FACULTY),
                    new Claim("cms_dept_id", "7"),
                    new Claim("cms_faculty_id", "88"),
                    new Claim("cms_ward_id", "501"),
                    new Claim("cms_ward_id", "502")
                },
                authenticationType: "Bearer");

            var httpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(identity)
            };
            httpContext.Items[SecurityConstants.CorrelationIdHeader] = "corr-ctx-99";

            var accessorMock = new Mock<IHttpContextAccessor>();
            accessorMock.SetupGet(a => a.HttpContext).Returns(httpContext);

            var userContext = new CurrentUserContext(accessorMock.Object);

            Assert.True(userContext.IsAuthenticated);
            Assert.Equal(1042L, userContext.UserId);
            Assert.Equal("anushka.das", userContext.Username);
            Assert.Equal(7L, userContext.DepartmentId);
            Assert.Equal(88L, userContext.FacultyId);
            Assert.Equal(new[] { 501L, 502L }, userContext.WardStudentIds);
            Assert.True(userContext.IsInRole(SecurityConstants.FACULTY));
            Assert.True(userContext.HasAnyRole(SecurityConstants.HOD, SecurityConstants.FACULTY));
            Assert.False(userContext.IsInRole(SecurityConstants.SUPER_ADMIN));
            Assert.Equal("corr-ctx-99", userContext.CorrelationId);
        }
    }
}
