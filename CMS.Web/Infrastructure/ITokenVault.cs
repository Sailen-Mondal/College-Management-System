// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Token vault abstraction storing API JWT and refresh tokens server-side by opaque session ID.

using System;
using System.Threading;

namespace CMS.Web.Infrastructure
{
    public class TokenSessionEntry
    {
        public string SessionId { get; set; }

        public string AccessToken { get; set; }

        public string RefreshToken { get; set; }

        public DateTimeOffset AccessTokenExpiresAtUtc { get; set; }

        public DateTimeOffset RefreshTokenExpiresAtUtc { get; set; }

        public bool IsAccessTokenExpiringSoon(TimeSpan skew)
        {
            if (string.IsNullOrWhiteSpace(AccessToken))
            {
                return true;
            }

            return AccessTokenExpiresAtUtc <= DateTimeOffset.UtcNow.Add(skew);
        }
    }

    public interface ITokenVault
    {
        TokenSessionEntry Get(string sessionId);

        void Store(TokenSessionEntry entry);

        void Remove(string sessionId);

        SemaphoreSlim GetOrCreateRefreshLock(string sessionId);
    }
}
