using System.Net;
using System.Threading.Tasks;
using MiniHttpServer.Framework.Handlers;

namespace MiniHttpServer.Framework.UnitTests.Handlers
{
    [TestClass]
    public class RequestHandlerTests
    {
        private class FakeHandler : RequestHandler
        {
            public bool Called { get; private set; }
            public override Task HandleAsync(HttpListenerContext context)
            {
                Called = true;
                return Task.CompletedTask;
            }
        }

        private class ChainHandler : RequestHandler
        {
            public bool NextCalled { get; private set; }
            public override async Task HandleAsync(HttpListenerContext context)
            {
                await HandleNextAsync(context);
                NextCalled = true;
            }
        }

        [TestMethod]
        public async Task SetNext_NextHandlerIsCalled()
        {
            var first = new ChainHandler();
            var second = new FakeHandler();
            first.SetNext(second);

            await first.HandleAsync(null!);

            Assert.IsTrue(second.Called);
            Assert.IsTrue(first.NextCalled);
        }

        [TestMethod]
        public async Task HandleNextAsync_NoNext_DoesNotThrow()
        {
            var handler = new ChainHandler();

            await handler.HandleAsync(null!);

            Assert.IsTrue(handler.NextCalled);
        }
    }
}