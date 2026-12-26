using MiniHttpServer.Services.Authentication;

namespace MiniHttpServer.Framework.UnitTests.Authentication
{
    [TestClass]
    public class UserSessionServiceTests
    {
        [TestMethod]
        public void CreateSession_ValidUserId_ReturnsNonEmptyId()
        {
            var service = new UserSessionService();

            string sessionId = service.CreateSession(1);

            Assert.IsFalse(string.IsNullOrWhiteSpace(sessionId));
        }

        [TestMethod]
        public void CreateSession_TwoCalls_ReturnsUniqueIds()
        {
            var service = new UserSessionService();

            string id1 = service.CreateSession(1);
            string id2 = service.CreateSession(1);

            Assert.AreNotEqual(id1, id2);
        }

        [TestMethod]
        public void GetUserId_ActiveSession_ReturnsUserId()
        {
            var service = new UserSessionService();
            string sessionId = service.CreateSession(42);

            int? userId = service.GetUserId(sessionId);

            Assert.AreEqual(42, userId);
        }

        [TestMethod]
        public void GetUserId_UnknownSession_ReturnsNull()
        {
            var service = new UserSessionService();

            int? userId = service.GetUserId("unknown-session");

            Assert.IsNull(userId);
        }

        [TestMethod]
        public void GetUserId_NullSession_ReturnsNull()
        {
            var service = new UserSessionService();

            int? userId = service.GetUserId(null);

            Assert.IsNull(userId);
        }

        [TestMethod]
        public void GetUserId_WhitespaceSession_ReturnsNull()
        {
            var service = new UserSessionService();

            int? userId = service.GetUserId("   ");

            Assert.IsNull(userId);
        }

        [TestMethod]
        public void RemoveSession_ActiveSession_RemovesSession()
        {
            var service = new UserSessionService();
            string sessionId = service.CreateSession(10);

            service.RemoveSession(sessionId);

            Assert.IsNull(service.GetUserId(sessionId));
        }

        [TestMethod]
        public void RemoveSession_UnknownSession_DoesNotThrow()
        {
            var service = new UserSessionService();

            service.RemoveSession("unknown-session");

            Assert.IsNull(service.GetUserId("unknown-session"));
        }

        [TestMethod]
        public void RemoveSession_Null_DoesNotThrow()
        {
            var service = new UserSessionService();

            service.RemoveSession(null);

            Assert.IsNull(service.GetUserId(null));
        }
    }
}