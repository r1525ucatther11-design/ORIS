using MiniHttpServer.Framework.Content;

namespace MiniHttpServer.Framework.UnitTests.Content
{
    [TestClass]
    public class MimeTypeProviderTests
    {
        [TestMethod]
        public void GetContentType_HtmlFile_ReturnsTextHtml()
        {
            string result = MimeTypeProvider.GetContentType("index.html");
            Assert.AreEqual("text/html; charset=utf-8", result);
        }

        [TestMethod]
        public void GetContentType_CssFile_ReturnsTextCss()
        {
            string result = MimeTypeProvider.GetContentType("style.css");
            Assert.AreEqual("text/css; charset=utf-8", result);
        }

        [TestMethod]
        public void GetContentType_JsFile_ReturnsTextJavascript()
        {
            string result = MimeTypeProvider.GetContentType("script.js");
            Assert.AreEqual("text/javascript; charset=utf-8", result);
        }

        [TestMethod]
        public void GetContentType_JsonFile_ReturnsApplicationJson()
        {
            string result = MimeTypeProvider.GetContentType("data.json");
            Assert.AreEqual("application/json; charset=utf-8", result);
        }

        [TestMethod]
        public void GetContentType_PngFile_ReturnsImagePng()
        {
            string result = MimeTypeProvider.GetContentType("logo.png");
            Assert.AreEqual("image/png", result);
        }

        [TestMethod]
        public void GetContentType_UnknownExtension_ReturnsOctetStream()
        {
            string result = MimeTypeProvider.GetContentType("file.unknown");
            Assert.AreEqual("application/octet-stream", result);
        }

        [TestMethod]
        public void GetContentType_UpperCaseExtension_ReturnsCorrectType()
        {
            string result = MimeTypeProvider.GetContentType("IMAGE.PNG");
            Assert.AreEqual("image/png", result);
        }
    }
}