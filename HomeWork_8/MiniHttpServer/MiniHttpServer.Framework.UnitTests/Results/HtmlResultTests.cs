using System.Text;
using MiniHttpServer.Framework.Results;

namespace MiniHttpServer.Framework.UnitTests.Results
{
    [TestClass]
    public class HtmlResultTests
    {
        [TestMethod]
        public void Build_ValidHtml_ReturnsCorrectBodyAndContentType()
        {
            var result = new HtmlResult("<h1>Hello</h1>");

            var (body, contentType, statusCode) = result.Build();

            Assert.AreEqual("text/html; charset=utf-8", contentType);
            Assert.AreEqual(200, statusCode);
            Assert.AreEqual("<h1>Hello</h1>", Encoding.UTF8.GetString(body));
        }

        [TestMethod]
        public void Build_CustomStatusCode_ReturnsCustomStatusCode()
        {
            var result = new HtmlResult("<h1>Error</h1>", 500);

            var (_, _, statusCode) = result.Build();

            Assert.AreEqual(500, statusCode);
        }
    }
}