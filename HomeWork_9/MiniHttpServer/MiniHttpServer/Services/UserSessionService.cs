using System.Collections.Concurrent;
using MiniHttpServer.Framework.Authentication;

namespace MiniHttpServer.Services.Authentication
{
    public sealed class UserSessionService : IUserSessionService
    {
        private readonly ConcurrentDictionary<string, (int UserId, DateTime Expires)> _sessions = new();

        public string CreateSession(int userId)
        {
            string sessionId = Guid.NewGuid().ToString("N");
            _sessions[sessionId] = (userId, DateTime.UtcNow.AddMinutes(30));
            return sessionId;
        }

        public int? GetUserId(string? sessionId)
        {
            if (string.IsNullOrWhiteSpace(sessionId)) return null;
            if (!_sessions.TryGetValue(sessionId, out var session)) return null;
            
            if (session.Expires <= DateTime.UtcNow)
            {
                _sessions.TryRemove(sessionId, out _);
                return null;
            }
            return session.UserId;
        }

        public void RemoveSession(string? sessionId)
        {
            if (!string.IsNullOrWhiteSpace(sessionId)) _sessions.TryRemove(sessionId, out _);
        }
    }
}