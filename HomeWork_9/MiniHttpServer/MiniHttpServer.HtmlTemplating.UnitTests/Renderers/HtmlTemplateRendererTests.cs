using MiniHttpServer.HtmlTemplating;

namespace MiniHttpServer.HtmlTemplating.UnitTests.Renderers
{
    [TestClass]
    public class HtmlTemplateRendererTests
    {
        private class UserModel
        {
            public string? Name { get; set; }
            public string? Group { get; set; }
            public int Age { get; set; }
            public bool IsActive { get; set; }
            public bool IsAdmin { get; set; }
            public Address? Address { get; set; }
        }

        private class Address
        {
            public string? City { get; set; }
            public string? Street { get; set; }
        }

        private class TagModel
        {
            public string? Name { get; set; }
        }

        private class ItemModel
        {
            public string? Name { get; set; }
            public List<TagModel>? Tags { get; set; }
        }

        private class ListModel
        {
            public List<ItemModel>? Items { get; set; }
        }

        private class CombinedModel
        {
            public bool IsActive { get; set; }
            public List<ItemModel>? Items { get; set; }
        }

        [TestMethod]
        public void RenderFromString_ValidProperty_ReplacesPlaceholder()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "<h1>${Name}</h1>";
            var model = new UserModel { Name = "Alex" };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("<h1>Alex</h1>", result);
        }

        [TestMethod]
        public void RenderFromString_MultipleProperties_ReplacesAllPlaceholders()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "<p>${Name} ${Group} ${Age}</p>";
            var model = new UserModel { Name = "Alex", Group = "11-541", Age = 20 };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("<p>Alex 11-541 20</p>", result);
        }

        [TestMethod]
        public void RenderFromString_RepeatedProperty_ReplacesAllOccurrences()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "${Name} ${Name} ${Name}";
            var model = new UserModel { Name = "Alex" };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("Alex Alex Alex", result);
        }

        [TestMethod]
        public void RenderFromString_NestedProperty_ReplacesPlaceholder()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "${Address.City}, ${Address.Street}";
            var model = new UserModel { Address = new Address { City = "Ivanovo", Street = "Lenina" } };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("Ivanovo, Lenina", result);
        }

        [TestMethod]
        public void RenderFromString_EmptyTemplate_ReturnsEmptyString()
        {
            var renderer = new HtmlTemplateRenderer();
            var model = new UserModel { Name = "Alex" };

            string result = renderer.RenderFromString("", model);

            Assert.AreEqual("", result);
        }

        [TestMethod]
        public void RenderFromString_TrueCondition_RendersIfBlock()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "$if(IsActive)<p>Active</p>$endif";
            var model = new UserModel { IsActive = true };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("<p>Active</p>", result);
        }

        [TestMethod]
        public void RenderFromString_FalseCondition_DoesNotRenderIfBlock()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "$if(IsActive)<p>Active</p>$endif";
            var model = new UserModel { IsActive = false };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("", result);
        }

        [TestMethod]
        public void RenderFromString_FalseCondition_RendersElseBlock()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "$if(IsActive)<p>Active</p>$else<p>Inactive</p>$endif";
            var model = new UserModel { IsActive = false };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("<p>Inactive</p>", result);
        }

        [TestMethod]
        public void RenderFromString_Collection_RendersAllItems()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "$foreach(var item in Items)<li>${item.Name}</li>$endfor";
            var model = new ListModel
            {
                Items = new List<ItemModel>
                {
                    new ItemModel { Name = "One" },
                    new ItemModel { Name = "Two" }
                }
            };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("<li>One</li><li>Two</li>", result);
        }

        [TestMethod]
        public void RenderFromString_EmptyCollection_ReturnsEmptyString()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "$foreach(var item in Items)<li>${item.Name}</li>$endfor";
            var model = new ListModel { Items = new List<ItemModel>() };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("", result);
        }

        [TestMethod]
        public void RenderFromString_NestedIf_RendersInnerBlock()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "$if(IsActive)$if(IsAdmin)<p>Admin</p>$else<p>User</p>$endif$endif";
            var model = new UserModel { IsActive = true, IsAdmin = false };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("<p>User</p>", result);
        }

        [TestMethod]
        public void RenderFromString_NestedForeach_RendersInnerItems()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "$foreach(var item in Items)<ul>$foreach(var tag in item.Tags)<li>${tag.Name}</li>$endfor</ul>$endfor";
            var model = new ListModel
            {
                Items = new List<ItemModel>
                {
                    new ItemModel { Name = "One", Tags = new List<TagModel> { new TagModel { Name = "a" }, new TagModel { Name = "b" } } },
                    new ItemModel { Name = "Two", Tags = new List<TagModel> { new TagModel { Name = "c" } } }
                }
            };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("<ul><li>a</li><li>b</li></ul><ul><li>c</li></ul>", result);
        }

        [TestMethod]
        public void RenderFromString_IfAndForeachTogether_RendersCorrectly()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "$if(IsActive)$foreach(var item in Items)<li>${item.Name}</li>$endfor$endif";
            var model = new CombinedModel
            {
                IsActive = true,
                Items = new List<ItemModel> { new ItemModel { Name = "One" } }
            };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("<li>One</li>", result);
        }

        [TestMethod]
        public void RenderFromString_InvalidIfSyntax_ReturnsUnchanged()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "$if(IsActive)<p>Broken";
            var model = new UserModel { IsActive = true };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("$if(IsActive)<p>Broken", result);
        }

        [TestMethod]
        public void RenderFromString_UnknownProperty_ReturnsEmptyString()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "${Unknown}";
            var model = new UserModel { Name = "Alex" };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("", result);
        }

        [TestMethod]
        public void RenderFromFile_ValidFile_RendersTemplate()
        {
            var renderer = new HtmlTemplateRenderer();
            string inputPath = Path.Combine(Path.GetTempPath(), $"tpl_{Guid.NewGuid():N}.html");
            File.WriteAllText(inputPath, "<p>${Name}</p>");
            var model = new UserModel { Name = "Alex" };
            try
            {
                string result = renderer.RenderFromFile(inputPath, model);
                Assert.AreEqual("<p>Alex</p>", result);
            }
            finally
            {
                File.Delete(inputPath);
            }
        }

        [TestMethod]
        public void RenderToFile_ValidInput_WritesRenderedFile()
        {
            var renderer = new HtmlTemplateRenderer();
            string inputPath = Path.Combine(Path.GetTempPath(), $"tpl_in_{Guid.NewGuid():N}.html");
            string outputPath = Path.Combine(Path.GetTempPath(), $"tpl_out_{Guid.NewGuid():N}.html");
            File.WriteAllText(inputPath, "<p>${Name}</p>");
            var model = new UserModel { Name = "Alex" };
            try
            {
                string result = renderer.RenderToFile(inputPath, outputPath, model);
                Assert.AreEqual("<p>Alex</p>", result);
                Assert.AreEqual("<p>Alex</p>", File.ReadAllText(outputPath));
            }
            finally
            {
                if (File.Exists(inputPath)) File.Delete(inputPath);
                if (File.Exists(outputPath)) File.Delete(outputPath);
            }
        }

        [TestMethod]
        public void RenderFromString_NullTemplate_ThrowsArgumentNullException()
        {
            var renderer = new HtmlTemplateRenderer();
            var model = new UserModel { Name = "Alex" };

            Assert.ThrowsExactly<ArgumentNullException>(() => renderer.RenderFromString(null!, model));
        }

        [TestMethod]
        public void RenderFromString_NegatedCondition_RendersIfBlock()
        {
            var renderer = new HtmlTemplateRenderer();
            string template = "$if(!IsActive)<p>Inactive</p>$endif";
            var model = new UserModel { IsActive = false };

            string result = renderer.RenderFromString(template, model);

            Assert.AreEqual("<p>Inactive</p>", result);
        }
    }
}
