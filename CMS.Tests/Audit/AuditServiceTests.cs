// Author: Sailen Mondal
// Date: 2026-12-02
// Purpose: Unit tests for SqlAuditService and AuditQueryService verifying module mapping, context capture, and filters.

using CMS.Business.Audit;
using CMS.Business.Common;
using CMS.DataAccess.Audit;
using CMS.Models.Audit;
using CMS.Models.Common;
using Moq;
using Xunit;

namespace CMS.Tests.Audit
{
    public sealed class AuditServiceTests
    {
        [Fact]
        public async Task SqlAuditService_ExtractsModuleCodeAndPopulatesCurrentUserContext()
        {
            var repoMock = new Mock<IAuditRepository>();
            AuditLogInsertDto? captured = null;
            repoMock.Setup(r => r.InsertAsync(It.IsAny<AuditLogInsertDto>(), It.IsAny<CancellationToken>()))
                .Callback<AuditLogInsertDto, CancellationToken>((dto, _) => captured = dto)
                .ReturnsAsync(501L);

            var userMock = new Mock<ICurrentUserContext>();
            userMock.SetupGet(u => u.UserId).Returns(9);
            userMock.SetupGet(u => u.Username).Returns("registrar.priya");
            userMock.SetupGet(u => u.RoleCodes).Returns(new[] { SecurityConstants.REGISTRAR });
            userMock.SetupGet(u => u.IpAddress).Returns("10.0.0.5");
            userMock.SetupGet(u => u.CorrelationId).Returns("corr-aud-1");

            var service = new SqlAuditService(repoMock.Object, userMock.Object);

            await service.WriteAsync(new AuditLogWriteRequest
            {
                Action = "upsert",
                EntityName = "auth.Users",
                EntityId = "42",
                NewValuesJson = "{\"isActive\":true}"
            });

            Assert.NotNull(captured);
            Assert.Equal("AUTH", captured.ModuleCode);
            Assert.Equal("UPSERT", captured.Action);
            Assert.Equal("auth.Users", captured.EntityName);
            Assert.Equal("42", captured.EntityId);
            Assert.Equal(9L, captured.UserId);
            Assert.Equal("registrar.priya", captured.UserName);
            Assert.Equal("REGISTRAR", captured.UserRole);
            Assert.Equal("10.0.0.5", captured.IpAddress);
            Assert.Equal("corr-aud-1", captured.CorrelationId);
        }

        [Fact]
        public async Task AuditQueryService_RejectsInvertedDateRangeAndNormalizesFilters()
        {
            var repoMock = new Mock<IAuditRepository>();
            var queryService = new AuditQueryService(repoMock.Object);

            await Assert.ThrowsAsync<ArgumentException>(() =>
                queryService.SearchAsync(new AuditLogSearchRequestDto
                {
                    FromUtc = new DateTimeOffset(2026, 12, 10, 0, 0, 0, TimeSpan.Zero),
                    ToUtc = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero)
                }));

            repoMock.Setup(r => r.SearchAsync(It.IsAny<AuditLogSearchRequestDto>(), It.IsAny<CancellationToken>()))
                .ReturnsAsync(new PagedResult<AuditLogEntryDto> { PageNumber = 1, PageSize = 25, TotalCount = 0 });

            var req = new AuditLogSearchRequestDto
            {
                ModuleCode = " auth ",
                Action = " login_success ",
                PageNumber = 0,
                PageSize = 500
            };

            var res = await queryService.SearchAsync(req);

            Assert.NotNull(res);
            Assert.Equal("AUTH", req.ModuleCode);
            Assert.Equal("LOGIN_SUCCESS", req.Action);
            Assert.Equal(1, req.PageNumber);
            Assert.Equal(200, req.PageSize);
        }
    }
}
