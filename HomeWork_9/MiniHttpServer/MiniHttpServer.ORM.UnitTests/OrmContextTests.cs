using MiniHttpServer.ORM;

namespace MiniHttpServer.ORM.UnitTests
{
    [TestClass]
    public class OrmContextTests
    {
        private class UserModel
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Email { get; set; } = string.Empty;
            public int Age { get; set; }
        }

        private class ProductModel
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public decimal Price { get; set; }
        }

        [TestMethod]
        public void Escape_ValidIdentifier_ReturnsEscaped()
        {
            string result = SqlIdentifierValidator.Escape("Users");
            Assert.AreEqual("[Users]", result);
        }

        [TestMethod]
        public void Escape_ValidIdentifierWithUnderscore_ReturnsEscaped()
        {
            string result = SqlIdentifierValidator.Escape("user_table_1");
            Assert.AreEqual("[user_table_1]", result);
        }

        [TestMethod]
        public void Escape_EmptyIdentifier_ThrowsArgumentException()
        {
            Assert.ThrowsExactly<ArgumentException>(() => SqlIdentifierValidator.Escape(""));
        }

        [TestMethod]
        public void Escape_WhitespaceIdentifier_ThrowsArgumentException()
        {
            Assert.ThrowsExactly<ArgumentException>(() => SqlIdentifierValidator.Escape("   "));
        }

        [TestMethod]
        public void Escape_IdentifierWithSemicolon_ThrowsArgumentException()
        {
            Assert.ThrowsExactly<ArgumentException>(() => SqlIdentifierValidator.Escape("Users; DROP TABLE Users"));
        }

        [TestMethod]
        public void Escape_IdentifierStartingWithDigit_ThrowsArgumentException()
        {
            Assert.ThrowsExactly<ArgumentException>(() => SqlIdentifierValidator.Escape("1Users"));
        }

        [TestMethod]
        public void Escape_IdentifierWithDash_ThrowsArgumentException()
        {
            Assert.ThrowsExactly<ArgumentException>(() => SqlIdentifierValidator.Escape("user-table"));
        }

        [TestMethod]
        public void BuildSelectAll_ValidTable_ReturnsSelectQuery()
        {
            string sql = SqlCommandBuilder.BuildSelectAll("Users");
            Assert.AreEqual("SELECT * FROM [Users]", sql);
        }

        [TestMethod]
        public void BuildSelectById_ValidTable_ReturnsSelectByIdQuery()
        {
            string sql = SqlCommandBuilder.BuildSelectById("Users");
            Assert.AreEqual("SELECT * FROM [Users] WHERE [Id] = @Id", sql);
        }

        [TestMethod]
        public void BuildInsert_UserModel_ExcludesIdAndUsesParameters()
        {
            var user = new UserModel { Name = "Alex", Email = "alex@example.com", Age = 20 };

            var data = SqlCommandBuilder.BuildInsert("Users", user);

            Assert.AreEqual("INSERT INTO [Users] ([Name], [Email], [Age]) VALUES (@Name, @Email, @Age)", data.Sql);
            Assert.AreEqual("Alex", data.Parameters["@Name"]);
            Assert.AreEqual("alex@example.com", data.Parameters["@Email"]);
            Assert.AreEqual(20, data.Parameters["@Age"]);
            Assert.DoesNotContain("@Id", data.Parameters.Keys);
        }

        [TestMethod]
        public void BuildInsert_ProductModel_ExcludesIdAndUsesParameters()
        {
            var product = new ProductModel { Name = "Book", Price = 10.50m };

            var data = SqlCommandBuilder.BuildInsert("Products", product);

            Assert.AreEqual("INSERT INTO [Products] ([Name], [Price]) VALUES (@Name, @Price)", data.Sql);
            Assert.AreEqual("Book", data.Parameters["@Name"]);
            Assert.AreEqual(10.50m, data.Parameters["@Price"]);
        }

        [TestMethod]
        public void BuildUpdate_UserModel_UsesParametersAndId()
        {
            var user = new UserModel { Name = "Oleg", Email = "oleg@example.com", Age = 23 };

            var data = SqlCommandBuilder.BuildUpdate("Users", 5, user);

            Assert.AreEqual("UPDATE [Users] SET [Name] = @Name, [Email] = @Email, [Age] = @Age WHERE [Id] = @Id", data.Sql);
            Assert.AreEqual(5, data.Parameters["@Id"]);
            Assert.AreEqual("Oleg", data.Parameters["@Name"]);
        }

        [TestMethod]
        public void BuildUpdate_DoesNotIncludeIdInSet()
        {
            var user = new UserModel { Name = "Oleg" };

            var data = SqlCommandBuilder.BuildUpdate("Users", 5, user);

            Assert.DoesNotContain("SET [Id]", data.Sql);
        }

        [TestMethod]
        public void BuildDelete_ValidTableAndId_ReturnsDeleteQuery()
        {
            var data = SqlCommandBuilder.BuildDelete("Users", 42);

            Assert.AreEqual("DELETE FROM [Users] WHERE [Id] = @Id", data.Sql);
            Assert.AreEqual(42, data.Parameters["@Id"]);
        }

        [TestMethod]
        public void BuildDelete_InvalidTable_ThrowsArgumentException()
        {
            Assert.ThrowsExactly<ArgumentException>(() => SqlCommandBuilder.BuildDelete("Users; DROP TABLE Users", 1));
        }

        [TestMethod]
        public void OrmContext_EmptyConnectionString_ThrowsArgumentException()
        {
            Assert.ThrowsExactly<ArgumentException>(() => new OrmContext(""));
        }

        [TestMethod]
        public void OrmContext_WhitespaceConnectionString_ThrowsArgumentException()
        {
            Assert.ThrowsExactly<ArgumentException>(() => new OrmContext("   "));
        }

        [TestMethod]
        public void GetAllAsync_InvalidTableName_ThrowsArgumentException()
        {
            var orm = new OrmContext("Server=localhost;Database=OrisDb;User Id=sa;Password=test;TrustServerCertificate=True;");

            Assert.ThrowsExactlyAsync<ArgumentException>(async () =>
                await orm.GetAllAsync<UserModel>("Users; DROP TABLE Users"));
        }

        [TestMethod]
        public void GetByIdAsync_InvalidTableName_ThrowsArgumentException()
        {
            var orm = new OrmContext("Server=localhost;Database=OrisDb;User Id=sa;Password=test;TrustServerCertificate=True;");

            Assert.ThrowsExactlyAsync<ArgumentException>(async () =>
                await orm.GetByIdAsync<UserModel>("Users; DROP TABLE Users", 1));
        }

        [TestMethod]
        public void EntityMapper_GetWritableProperties_ReturnsOnlyWritablePublicProperties()
        {
            var props = EntityMapper.GetWritableProperties<UserModel>();

            Assert.HasCount(4, props);
            Assert.IsTrue(props.Any(p => p.Name == "Id"));
            Assert.IsTrue(props.Any(p => p.Name == "Name"));
            Assert.IsTrue(props.Any(p => p.Name == "Email"));
            Assert.IsTrue(props.Any(p => p.Name == "Age"));
        }

        [TestMethod]
        public void EntityMapper_MapReaderRow_MapsColumnsToProperties()
        {
            var user = new UserModel();
            var props = EntityMapper.GetWritableProperties<UserModel>();
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "Id", 0 }, { "Name", 1 }, { "Email", 2 }, { "Age", 3 }
            };
            object[] values = { 7, "Alex", "alex@example.com", 20 };

            EntityMapper.MapReaderRow(
                user,
                props,
                columns,
                i => values[i],
                _ => false);

            Assert.AreEqual(7, user.Id);
            Assert.AreEqual("Alex", user.Name);
            Assert.AreEqual("alex@example.com", user.Email);
            Assert.AreEqual(20, user.Age);
        }

        [TestMethod]
        public void EntityMapper_MapReaderRow_ConvertsDecimalAndInt()
        {
            var product = new ProductModel();
            var props = EntityMapper.GetWritableProperties<ProductModel>();
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "Id", 0 }, { "Name", 1 }, { "Price", 2 }
            };
            object[] values = { 3, "Book", 10.50m };

            EntityMapper.MapReaderRow(
                product,
                props,
                columns,
                i => values[i],
                _ => false);

            Assert.AreEqual(3, product.Id);
            Assert.AreEqual("Book", product.Name);
            Assert.AreEqual(10.50m, product.Price);
        }

        [TestMethod]
        public void EntityMapper_MapReaderRow_SkipsUnknownColumns()
        {
            var user = new UserModel();
            var props = EntityMapper.GetWritableProperties<UserModel>();
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "Id", 0 }, { "Unknown", 1 }
            };
            object[] values = { 5, "Ignored" };

            EntityMapper.MapReaderRow(
                user,
                props,
                columns,
                i => values[i],
                _ => false);

            Assert.AreEqual(5, user.Id);
            Assert.AreEqual(string.Empty, user.Name);
        }

        [TestMethod]
        public void EntityMapper_MapReaderRow_NullForNonNullableValueType_KeepsDefault()
        {
            var user = new UserModel { Age = 33 };
            var props = EntityMapper.GetWritableProperties<UserModel>();
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "Age", 0 }
            };
            object[] values = { null! };

            EntityMapper.MapReaderRow(
                user,
                props,
                columns,
                i => values[i],
                _ => true);

            Assert.AreEqual(33, user.Age);
        }

        [TestMethod]
        public void EntityMapper_MapReaderRow_NullForNullableReferenceType_SetsNull()
        {
            var user = new UserModel { Name = "Old" };
            var props = EntityMapper.GetWritableProperties<UserModel>();
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "Name", 0 }
            };
            object[] values = { null! };

            EntityMapper.MapReaderRow(
                user,
                props,
                columns,
                i => values[i],
                _ => true);

            Assert.IsNull(user.Name);
        }
    }
}