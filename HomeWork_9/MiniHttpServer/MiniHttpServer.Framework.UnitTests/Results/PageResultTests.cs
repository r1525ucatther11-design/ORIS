using System.Text;
using MiniHttpServer.Framework.Results;
using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.Framework.UnitTests.Results
{
    [TestClass]
    public class PageResultTests
    {
        private class FakeRenderer : IHtmlTemplateRenderer
        {
            public string LastFilePath { get; private set; } = "";
            public string LastTemplate { get; private set; } = "";

            public string RenderFromString(string htmlTemplate, object dataModel)
            {
                LastTemplate = htmlTemplate;
                return "rendered-from-string";
            }

            public string RenderFromFile(string filePath, object dataModel)
            {
                LastFilePath = filePath;
                return "rendered-from-file";
            }

            public string RenderToFile(string inputFilePath, string outputFilePath, object dataModel)
                => "written";
        }

        [TestMethod]
        public void Build_WithFakeRenderer_ReturnsRenderedBody()
        {
            var renderer = new FakeRenderer();
            var page = new PageResult("Test.html", new { Name = "Alex" }, renderer);

            var (body, contentType, statusCode) = page.Build();

            Assert.AreEqual("text/html; charset=utf-8", contentType);
            Assert.AreEqual(200, statusCode);
            Assert.AreEqual("rendered-from-file", Encoding.UTF8.GetString(body));
            Assert.EndsWith("Test.html", renderer.LastFilePath);
        }
    }
}