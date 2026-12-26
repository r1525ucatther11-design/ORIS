using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Authentication;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Services.Authentication;

namespace MiniHttpServer.Framework.UnitTests.Authentication
{
    [TestClass]
    public class AuthorizationCheckerTests
    {
        private class ControllerWithoutAuthorize : BaseController
        {
            [Get]
            public IHttpResult PublicAction() => new HtmlResult("public");
        }

        [Controller]
        private class ControllerWithAuthorizeOnMethod : BaseController
        {
            [Get]
            [Authorize]
            public IHttpResult PrivateAction() => new HtmlResult("private");
        }

        [Controller]
        [Authorize]
        private class ControllerWithAuthorizeOnClass : BaseController
        {
            [Get]
            public IHttpResult SecretAction() => new HtmlResult("secret");
        }

        private AuthorizationChecker CreateChecker()
        {
            return new AuthorizationChecker(new UserSessionService());
        }

        [TestMethod]
        public void IsAuthorized_NoAuthorizeAttribute_ReturnsTrue()
        {
            var checker = CreateChecker();
            var method = typeof(ControllerWithoutAuthorize).GetMethod(nameof(ControllerWithoutAuthorize.PublicAction))!;

            bool result = checker.IsAuthorized(typeof(ControllerWithoutAuthorize), method, null);

            Assert.IsTrue(result);
        }

        [TestMethod]
        public void IsAuthorized_AuthorizeOnMethod_NoSession_ReturnsFalse()
        {
            var checker = CreateChecker();
            var method = typeof(ControllerWithAuthorizeOnMethod).GetMethod(nameof(ControllerWithAuthorizeOnMethod.PrivateAction))!;

            bool result = checker.IsAuthorized(typeof(ControllerWithAuthorizeOnMethod), method, null);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public void IsAuthorized_AuthorizeOnMethod_ValidSession_ReturnsTrue()
        {
            var sessionService = new UserSessionService();
            var checker = new AuthorizationChecker(sessionService);
            string sessionId = sessionService.CreateSession(1);
            var method = typeof(ControllerWithAuthorizeOnMethod).GetMethod(nameof(ControllerWithAuthorizeOnMethod.PrivateAction))!;

            bool result = checker.IsAuthorized(typeof(ControllerWithAuthorizeOnMethod), method, sessionId);

            Assert.IsTrue(result);
        }

        [TestMethod]
        public void IsAuthorized_AuthorizeOnClass_NoSession_ReturnsFalse()
        {
            var checker = CreateChecker();
            var method = typeof(ControllerWithAuthorizeOnClass).GetMethod(nameof(ControllerWithAuthorizeOnClass.SecretAction))!;

            bool result = checker.IsAuthorized(typeof(ControllerWithAuthorizeOnClass), method, null);

            Assert.IsFalse(result);
        }

        [TestMethod]
        public void IsAuthorized_AuthorizeOnClass_ValidSession_ReturnsTrue()
        {
            var sessionService = new UserSessionService();
            var checker = new AuthorizationChecker(sessionService);
            string sessionId = sessionService.CreateSession(1);
            var method = typeof(ControllerWithAuthorizeOnClass).GetMethod(nameof(ControllerWithAuthorizeOnClass.SecretAction))!;

            bool result = checker.IsAuthorized(typeof(ControllerWithAuthorizeOnClass), method, sessionId);

            Assert.IsTrue(result);
        }

        [TestMethod]
        public void IsAuthorized_UnknownSessionId_ReturnsFalse()
        {
            var checker = CreateChecker();
            var method = typeof(ControllerWithAuthorizeOnMethod).GetMethod(nameof(ControllerWithAuthorizeOnMethod.PrivateAction))!;

            bool result = checker.IsAuthorized(typeof(ControllerWithAuthorizeOnMethod), method, "unknown");

            Assert.IsFalse(result);
        }
    }
}