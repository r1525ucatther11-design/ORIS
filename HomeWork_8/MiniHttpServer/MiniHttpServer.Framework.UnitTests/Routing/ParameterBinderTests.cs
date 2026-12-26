using System.Reflection;
using MiniHttpServer.Framework.Routing;

namespace MiniHttpServer.Framework.UnitTests.Routing
{
    [TestClass]
    public class ParameterBinderTests
    {
        private class Sample
        {
            public void Method(int id, string name) { }
        }

        private ParameterInfo[] GetParameters()
        {
            return typeof(Sample).GetMethod(nameof(Sample.Method))!.GetParameters();
        }

        [TestMethod]
        public void Bind_GetWithQuery_ReturnsConvertedValues()
        {
            var parameters = GetParameters();
            var query = new Dictionary<string, string> { { "id", "42" }, { "name", "Alex" } };

            var args = ParameterBinder.Bind(
                parameters,
                "GET",
                null,
                new Dictionary<string, string>(),
                name => query.TryGetValue(name, out var v) ? v : null);

            Assert.AreEqual(42, args[0]);
            Assert.AreEqual("Alex", args[1]);
        }

        [TestMethod]
        public void Bind_PostWithForm_ReturnsConvertedValues()
        {
            var parameters = GetParameters();
            var form = new Dictionary<string, string> { { "id", "7" }, { "name", "Maria" } };

            var args = ParameterBinder.Bind(
                parameters,
                "POST",
                null,
                form,
                _ => null);

            Assert.AreEqual(7, args[0]);
            Assert.AreEqual("Maria", args[1]);
        }

        [TestMethod]
        public void Bind_MissingValues_ReturnsDefaults()
        {
            var parameters = GetParameters();

            var args = ParameterBinder.Bind(
                parameters,
                "GET",
                null,
                new Dictionary<string, string>(),
                _ => null);

            Assert.AreEqual(0, args[0]);
            Assert.IsNull(args[1]);
        }

        [TestMethod]
        public void Bind_InvalidNumberValue_ReturnsDefaultNumber()
        {
            var parameters = GetParameters();
            var query = new Dictionary<string, string> { { "id", "abc" }, { "name", "Alex" } };

            var args = ParameterBinder.Bind(
                parameters,
                "GET",
                null,
                new Dictionary<string, string>(),
                name => query.TryGetValue(name, out var v) ? v : null);

            Assert.AreEqual(0, args[0]);
            Assert.AreEqual("Alex", args[1]);
        }
    }
}