using System.Reflection;
using MiniHttpServer.Framework.Attributes;
using MiniHttpServer.Framework.Controllers;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.Framework.Routing;

namespace MiniHttpServer.Framework.UnitTests.Routing
{
    [TestClass]
    public class RouteResolverTests
    {
        [Controller]
        private class SampleController : BaseController
        {
            [Get]
            public IHttpResult Index() => new HtmlResult("index");

            [Post]
            public IHttpResult Login(string login, string password) => new JsonResult(new { login, password });

            [Get]
            public IHttpResult Info() => new JsonResult(new { ok = true });
        }

        private class NotAController
        {
            [Get]
            public IHttpResult Index() => new HtmlResult("no");
        }

        private RouteResolver CreateResolver()
        {
            return new RouteResolver(Assembly.GetExecutingAssembly());
        }

        [TestMethod]
        public void Resolve_ValidGetRoute_ReturnsResolvedRoute()
        {
            var resolver = CreateResolver();
            var route = resolver.Resolve("/sample/index", "GET");

            Assert.IsNotNull(route);
            Assert.AreEqual(typeof(SampleController), route.ControllerType);
            Assert.AreEqual("Index", route.Method.Name);
        }

        [TestMethod]
        public void Resolve_ValidPostRoute_ReturnsResolvedRoute()
        {
            var resolver = CreateResolver();
            var route = resolver.Resolve("/sample/login", "POST");

            Assert.IsNotNull(route);
            Assert.AreEqual("Login", route.Method.Name);
        }

        [TestMethod]
        public void Resolve_WrongHttpMethod_ReturnsNull()
        {
            var resolver = CreateResolver();
            var route = resolver.Resolve("/sample/login", "GET");

            Assert.IsNull(route);
        }

        [TestMethod]
        public void Resolve_UnknownController_ReturnsNull()
        {
            var resolver = CreateResolver();
            var route = resolver.Resolve("/unknown/index", "GET");

            Assert.IsNull(route);
        }

        [TestMethod]
        public void Resolve_UnknownMethod_ReturnsNull()
        {
            var resolver = CreateResolver();
            var route = resolver.Resolve("/sample/unknown", "GET");

            Assert.IsNull(route);
        }

        [TestMethod]
        public void Resolve_TooShortPath_ReturnsNull()
        {
            var resolver = CreateResolver();
            var route = resolver.Resolve("/sample", "GET");

            Assert.IsNull(route);
        }

        [TestMethod]
        public void Resolve_ClassWithoutControllerAttribute_ReturnsNull()
        {
            var resolver = CreateResolver();
            var route = resolver.Resolve("/notacontroller/index", "GET");

            Assert.IsNull(route);
        }
    }
}