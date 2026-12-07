# CMS.Web/Infrastructure

## Overview
Core HTTP BFF plumbing and server-side token custody infrastructure for `CMS.Web`. Provides the singleton `HttpClient` factory (`CmsApiClientFactory`), the `ITokenVault` abstraction and thread-safe in-memory store (`InMemoryTokenVault`), and `SingleFlightTokenDelegatingHandler` which attaches JWT Bearer tokens, propagates `X-Correlation-ID`, and serializes single-flight refresh token rotation per user session.

## Interface
- `ITokenVault.cs:TokenSessionEntry` - Holds `SessionId`, `AccessToken`, `RefreshToken`, `AccessTokenExpiresAtUtc`, `RefreshTokenExpiresAtUtc`, and `IsAccessTokenExpiringSoon(TimeSpan skew)`.
- `ITokenVault.cs:ITokenVault` - Interface defining `Get(string sessionId)`, `Store(TokenSessionEntry entry)`, `Remove(string sessionId)`, and `GetOrCreateRefreshLock(string sessionId)`.
- `InMemoryTokenVault.cs:InMemoryTokenVault` - Thread-safe `ConcurrentDictionary` implementation of `ITokenVault` exposing `Shared` singleton.
- `CmsApiClientFactory.cs:CmsApiClientFactory` - Static factory exposing `Instance` (`Lazy<HttpClient>`), `GetApiBaseUri()`, and `ConfigureServicePoint()`.
- `SingleFlightTokenDelegatingHandler.cs:SingleFlightTokenDelegatingHandler` - `DelegatingHandler` injecting `X-Correlation-ID`, `Authorization: Bearer`, proactive/reactive single-flight refresh (`api/v1/auth/refresh`), and one-time 401 retry.

## Invariants
- `InMemoryTokenVault.Store` throws `ArgumentNullException` for null entries and `ArgumentException` for blank `SessionId`; `Get` treats expired refresh tokens as absent and evicts them.
- `SingleFlightTokenDelegatingHandler` captures `correlationId`, `sessionId`, and buffered request content synchronously before `ConfigureAwait(false)` awaits, uses a 45-second `RefreshSkew`, and serializes refresh calls per `sessionId` via `SemaphoreSlim(1, 1)` with double-checked locking.
- `SingleFlightTokenDelegatingHandler` retries a cloned request at most once and only if refresh returns a distinct non-empty access token.
- `CmsApiClientFactory.GetApiBaseUri` defaults to `"https://localhost:7145/"`, enforces trailing `/`, and validates `UriKind.Absolute`.

## Side Effects
- Reads `ConfigurationManager.AppSettings["CmsApiBaseUrl"]` and configures `ServicePoint.ConnectionLeaseTimeout = 120000`.
- Mutates `InMemoryTokenVault` dictionaries (storing rotated tokens or removing sessions on 401/403 from refresh).
- Reads/writes `HttpContext.Current.Items[SecurityConstants.CorrelationIdHeader]` and injects headers on outbound `HttpRequestMessage`s.
- Sends `POST api/v1/auth/refresh` requests to `CMS.Api`.

## Verification
- Run: `msbuild CollegeManagementSystem.sln /m /p:Configuration=Release /nologo`
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
