using MiniHttpServer.Framework.Routing;

namespace MiniHttpServer.Framework.UnitTests.Routing
{
    [TestClass]
    public class FormParserTests
    {
        [TestMethod]
        public void Parse_ValidBody_ReturnsDictionary()
        {
            var result = FormParser.Parse("login=student&password=test123");
            Assert.AreEqual("student", result["login"]);
            Assert.AreEqual("test123", result["password"]);
        }

        [TestMethod]
        public void Parse_EmptyBody_ReturnsEmptyDictionary()
        {
            var result = FormParser.Parse("");
            Assert.IsEmpty(result);
        }

        [TestMethod]
        public void Parse_EncodedValues_DecodesCorrectly()
        {
            var result = FormParser.Parse("name=Alex+Smith&city=Ivanovo%20City");
            Assert.AreEqual("Alex Smith", result["name"]);
            Assert.AreEqual("Ivanovo City", result["city"]);
        }

        [TestMethod]
        public void Parse_SingleKeyWithoutValue_ReturnsEmptyStringValue()
        {
            var result = FormParser.Parse("flag");
            Assert.IsTrue(result.ContainsKey("flag"));
            Assert.AreEqual("", result["flag"]);
        }
    }
}