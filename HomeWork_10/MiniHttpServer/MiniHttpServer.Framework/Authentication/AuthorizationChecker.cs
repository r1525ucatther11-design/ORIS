using System.Reflection;
using MiniHttpServer.Framework.Attributes;

namespace MiniHttpServer.Framework.Authentication
{
    public class AuthorizationChecker
    {
        private readonly IUserSessionService _sessionService;

        public AuthorizationChecker(IUserSessionService sessionService)
        {
            _sessionService = sessionService;
        }

        public bool IsAuthorized(Type controllerType, MethodInfo method, string? sessionId)
        {
            bool requiresAuth = controllerType.IsDefined(typeof(AuthorizeAttribute), true)
                                || method.IsDefined(typeof(AuthorizeAttribute), true);

            if (!requiresAuth)
            {
                return true;
            }

            return _sessionService.GetUserId(sessionId).HasValue;
        }
    }
}