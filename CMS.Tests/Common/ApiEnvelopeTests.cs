// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Unit tests for ApiEnvelope<T>, ProblemDetailsDto, PagedModels, and SecurityConstants.

using CMS.Models.Common;
using Xunit;

namespace CMS.Tests.Common
{
    public sealed class ApiEnvelopeTests
    {
        [Fact]
        public void Ok_CreatesSuccessfulEnvelopeWithDataAndCorrelationId()
        {
            var payload = "pong";
            var envelope = ApiEnvelope<string>.Ok(payload, "corr-12345678");

            Assert.True(envelope.Success);
            Assert.Equal("pong", envelope.Data);
            Assert.Null(envelope.Error);
            Assert.Equal("corr-12345678", envelope.CorrelationId);
            Assert.True(envelope.TimestampUtc <= DateTimeOffset.UtcNow.AddSeconds(5));
        }

        [Fact]
        public void Fail_WithProblemDetails_PopulatesErrorAndClearsData()
        {
            var problem = new ProblemDetailsDto
            {
                Type = "https://httpstatuses.com/400",
                Title = "Validation Failed",
                Status = 400,
                Detail = "Invalid student admission number."
            };
            problem.Errors["ApplicationNo"] = new[] { "Required" };

            var envelope = ApiEnvelope<string>.Fail(problem, "corr-abcdef12");

            Assert.False(envelope.Success);
            Assert.Null(envelope.Data);
            Assert.NotNull(envelope.Error);
            Assert.Equal(400, envelope.Error.Status);
            Assert.Equal("Validation Failed", envelope.Error.Title);
            Assert.True(envelope.Error.Errors.ContainsKey("applicationno"));
            Assert.Equal("corr-abcdef12", envelope.CorrelationId);
        }

        [Fact]
        public void PagedModels_NormalizeAndComputePageMetadata()
        {
            var request = new PagedRequest { PageNumber = -3, PageSize = 500 };
            request.Normalize(maxPageSize: 100);

            Assert.Equal(1, request.PageNumber);
            Assert.Equal(100, request.PageSize);

            var result = new PagedResult<string>
            {
                Items = new List<string> { "Rahul", "Priya" },
                TotalCount = 55,
                PageNumber = 2,
                PageSize = 25
            };

            Assert.Equal(3, result.TotalPages);
            Assert.True(result.HasPreviousPage);
            Assert.True(result.HasNextPage);
        }

        [Fact]
        public void SecurityConstants_ExposesAllElevenCanonicalRoles()
        {
            Assert.Equal("X-Correlation-ID", SecurityConstants.CorrelationIdHeader);
            Assert.Equal("cms_sid", SecurityConstants.OwinSessionIdClaim);
            Assert.Equal("CmsApiClient", SecurityConstants.ApiClientName);
            Assert.Equal(11, SecurityConstants.Roles.All.Length);
            Assert.Contains(SecurityConstants.SUPER_ADMIN, SecurityConstants.Roles.All);
            Assert.Contains(SecurityConstants.PARENT, SecurityConstants.Roles.All);
        }
    }
}
