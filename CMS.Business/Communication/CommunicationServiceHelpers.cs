// Author: Anushka
// Date: 2026-12-03
// Purpose: Shared RBAC, validation, truncation, and audit helpers for Communication services.

using System.Globalization;
using System.Text.Json;
using CMS.Business.Common;
using CMS.Models.Common;

namespace CMS.Business.Communication
{
    internal static class CommunicationServiceHelpers
    {
        public static bool IsAuthenticated(ICurrentUserContext? currentUser)
        {
            return currentUser?.IsAuthenticated == true;
        }

        public static bool IsAdminStaff(ICurrentUserContext? currentUser)
        {
            return currentUser != null && currentUser.HasAnyRole(
                SecurityConstants.SUPER_ADMIN,
                SecurityConstants.PRINCIPAL,
                SecurityConstants.REGISTRAR);
        }

        public static bool CanManageCommunication(ICurrentUserContext? currentUser)
        {
            return currentUser != null && currentUser.HasAnyRole(
                SecurityConstants.SUPER_ADMIN,
                SecurityConstants.PRINCIPAL,
                SecurityConstants.REGISTRAR,
                SecurityConstants.HOD);
        }

        public static long RequireUserId(ICurrentUserContext? currentUser, string message)
        {
            if (currentUser?.IsAuthenticated != true || !currentUser.UserId.HasValue || currentUser.UserId.Value <= 0)
            {
                throw new UnauthorizedAccessException(message);
            }

            return currentUser.UserId.Value;
        }

        public static string NormalizeAllowed(string? value, IReadOnlyList<string> allowed, string fieldName)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"{fieldName} is required.", fieldName);
            }

            var trimmed = value.Trim();
            foreach (var candidate in allowed)
            {
                if (string.Equals(candidate, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    return candidate;
                }
            }

            throw new ArgumentException($"Unsupported {fieldName} value '{value}'.", fieldName);
        }

        public static string? NormalizeOptionalAllowed(string? value, IReadOnlyList<string> allowed, string fieldName)
        {
            return string.IsNullOrWhiteSpace(value) ? null : NormalizeAllowed(value, allowed, fieldName);
        }

        public static string RequireText(string? value, string fieldName, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException($"{fieldName} is required.", fieldName);
            }

            var trimmed = value.Trim();
            if (trimmed.Length > maxLength)
            {
                throw new ArgumentException($"{fieldName} cannot exceed {maxLength} characters.", fieldName);
            }

            return trimmed;
        }

        public static string? SafeTruncate(string? value, int maxLength)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return null;
            }

            var trimmed = value.Trim();
            return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
        }

        public static Task TryAuditAsync(
            IAuditService? auditService,
            ICurrentUserContext? currentUser,
            string action,
            string entityName,
            long entityId,
            object? oldValues,
            object? newValues,
            CancellationToken cancellationToken)
        {
            return TryAuditAsync(
                auditService,
                currentUser,
                action,
                entityName,
                entityId.ToString(CultureInfo.InvariantCulture),
                oldValues,
                newValues,
                cancellationToken);
        }

        public static async Task TryAuditAsync(
            IAuditService? auditService,
            ICurrentUserContext? currentUser,
            string action,
            string entityName,
            string entityId,
            object? oldValues,
            object? newValues,
            CancellationToken cancellationToken)
        {
            if (auditService == null)
            {
                return;
            }

            await auditService.WriteAsync(
                new AuditLogWriteRequest
                {
                    UserId = currentUser?.UserId,
                    Action = action,
                    EntityName = entityName,
                    EntityId = entityId,
                    OldValuesJson = oldValues == null ? null : JsonSerializer.Serialize(oldValues),
                    NewValuesJson = newValues == null ? null : JsonSerializer.Serialize(newValues),
                    IpAddress = currentUser?.IpAddress,
                    CorrelationId = currentUser?.CorrelationId
                },
                cancellationToken).ConfigureAwait(false);
        }
    }
}
