// Author: Sailen Mondal & Anushka
// Date: 2026-12-02
// Purpose: Thread-safe in-memory server-side token vault and per-session single-flight refresh lock registry.

using System;
using System.Collections.Concurrent;
using System.Threading;

namespace CMS.Web.Infrastructure
{
    public class InMemoryTokenVault : ITokenVault
    {
        public static ITokenVault Shared { get; } = new InMemoryTokenVault();

        private readonly ConcurrentDictionary<string, TokenSessionEntry> _tokens =
            new ConcurrentDictionary<string, TokenSessionEntry>(StringComparer.Ordinal);

        private readonly ConcurrentDictionary<string, SemaphoreSlim> _locks =
            new ConcurrentDictionary<string, SemaphoreSlim>(StringComparer.Ordinal);

        public TokenSessionEntry Get(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return null;
            }

            TokenSessionEntry entry;
            if (!_tokens.TryGetValue(sessionId, out entry))
            {
                return null;
            }

            if (entry.RefreshTokenExpiresAtUtc > DateTimeOffset.MinValue &&
                entry.RefreshTokenExpiresAtUtc <= DateTimeOffset.UtcNow)
            {
                Remove(sessionId);
                return null;
            }

            return entry;
        }

        public void Store(TokenSessionEntry entry)
        {
            if (entry == null)
            {
                throw new ArgumentNullException(nameof(entry));
            }

            if (string.IsNullOrWhiteSpace(entry.SessionId))
            {
                throw new ArgumentException("SessionId is required.", nameof(entry));
            }

            _tokens[entry.SessionId] = entry;
        }

        public void Remove(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                return;
            }

            TokenSessionEntry removed;
            _tokens.TryRemove(sessionId, out removed);
        }

        public SemaphoreSlim GetOrCreateRefreshLock(string sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId))
            {
                throw new ArgumentException("SessionId is required.", nameof(sessionId));
            }

            return _locks.GetOrAdd(sessionId, _ => new SemaphoreSlim(1, 1));
        }
    }
}
