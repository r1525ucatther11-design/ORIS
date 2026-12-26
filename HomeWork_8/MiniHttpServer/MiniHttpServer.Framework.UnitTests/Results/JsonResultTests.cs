using System.Text;
using System.Text.Json;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.UnitTests.Results
{
    [TestClass]
    public class JsonResultTests
    {
        [TestMethod]
        public void Build_ValidObject_ReturnsJsonBodyAndContentType()
        {
            var result = new JsonResult(new { Id = 1, Name = "Alex" });

            var (body, contentType, statusCode) = result.Build();

            Assert.AreEqual("application/json; charset=utf-8", contentType);
            Assert.AreEqual(200, statusCode);

            using var doc = JsonDocument.Parse(body);
            Assert.AreEqual(1, doc.RootElement.GetProperty("Id").GetInt32());
            Assert.AreEqual("Alex", doc.RootElement.GetProperty("Name").GetString());
        }

        [TestMethod]
        public void Build_CustomStatusCode_ReturnsCustomStatusCode()
        {
            var result = new JsonResult(new { Error = "Unauthorized" }, 401);

            var (_, _, statusCode) = result.Build();

            Assert.AreEqual(401, statusCode);
        }
    }
}