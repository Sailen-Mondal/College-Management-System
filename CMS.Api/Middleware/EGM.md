# CMS.Api Middleware

## Overview
HTTP pipeline middleware for request correlation ID validation/propagation and global unhandled exception translation into RFC 7807 `ProblemDetails` `ApiEnvelope<object>` responses.

## Interface
- `[CorrelationIdMiddleware.cs:CorrelationIdMiddleware]` - constructor `CorrelationIdMiddleware(RequestDelegate next)`; method `Task InvokeAsync(HttpContext context)`.
- `[GlobalExceptionMiddleware.cs:GlobalExceptionMiddleware]` - constructor `GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger, IHostEnvironment environment)`; method `Task InvokeAsync(HttpContext context)`.

## Invariants
- `CorrelationIdMiddleware` guards `next` and `context` with `ArgumentNullException.ThrowIfNull`; incoming `X-Correlation-ID` (after `Trim()`) must match `^[A-Za-z0-9\-_]{8,64}$`, otherwise a new 32-char lowercase hex `Guid` (`"N"`) is generated.
- `GlobalExceptionMiddleware` guards `next`, `logger`, `environment`, and `context` with `ArgumentNullException.ThrowIfNull`; catches exceptions only when `!context.Response.HasStarted`.
- Exception status mapping in `GlobalExceptionMiddleware`: `FluentValidation.ValidationException` -> `400` (property-grouped distinct error messages, `OrdinalIgnoreCase`), `ArgumentException` -> `400`, `UnauthorizedAccessException` -> `403` (fixed message), `KeyNotFoundException` -> `404`, and all other exceptions -> `500` (generic detail in Production, `exception.Message` in non-Production).

## Side Effects
- `CorrelationIdMiddleware` mutates `HttpContext.Items[SecurityConstants.CorrelationIdHeader]`, overwrites `HttpContext.TraceIdentifier`, registers a `Response.OnStarting` callback writing the `X-Correlation-ID` response header, and pushes `"CorrelationId"` onto Serilog `LogContext`.
- `GlobalExceptionMiddleware` logs via `ILogger` (`LogError` for status >= 500, `LogWarning` otherwise), sets `Response.StatusCode` and `Response.ContentType` (`"application/json"`), and writes JSON-serialized (`JsonSerializerDefaults.Web`) `ApiEnvelope<object>.Fail` to `Response.Body`.

## Verification
- Run: `dotnet test CMS.Tests/CMS.Tests.csproj`
