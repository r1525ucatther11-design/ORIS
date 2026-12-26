namespace MiniHttpServer.ORM
{
    public class SqlCommandData
    {
        public string Sql { get; init; } = "";
        public Dictionary<string, object?> Parameters { get; init; } = new();
    }

    public static class SqlCommandBuilder
    {
        public static string BuildSelectAll(string tableName)
        {
            return $"SELECT * FROM {SqlIdentifierValidator.Escape(tableName)}";
        }

        public static string BuildSelectById(string tableName)
        {
            return $"SELECT * FROM {SqlIdentifierValidator.Escape(tableName)} WHERE [Id] = @Id";
        }

        public static SqlCommandData BuildInsert<T>(string tableName, T entity)
            where T : class
        {
            string safeTable = SqlIdentifierValidator.Escape(tableName);
            var properties = typeof(T)
                .GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                .Where(p => p.CanRead && p.Name != "Id")
                .ToArray();

            if (properties.Length == 0)
                throw new InvalidOperationException("Модель не содержит свойств для вставки.");

            var columns = properties.Select(p => SqlIdentifierValidator.Escape(p.Name));
            var paramNames = properties.Select(p => "@" + p.Name);

            string sql = $"INSERT INTO {safeTable} ({string.Join(", ", columns)}) " +
                         $"VALUES ({string.Join(", ", paramNames)})";

            var parameters = new Dictionary<string, object?>();
            foreach (var p in properties)
                parameters["@" + p.Name] = p.GetValue(entity);

            return new SqlCommandData { Sql = sql, Parameters = parameters };
        }

        public static SqlCommandData BuildUpdate<T>(string tableName, int id, T entity)
            where T : class
        {
            string safeTable = SqlIdentifierValidator.Escape(tableName);
            var properties = typeof(T)
                .GetProperties(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance)
                .Where(p => p.CanRead && p.Name != "Id")
                .ToArray();

            if (properties.Length == 0)
                throw new InvalidOperationException("Модель не содержит свойств для обновления.");

            var assignments = properties.Select(p =>
                $"{SqlIdentifierValidator.Escape(p.Name)} = @{p.Name}");

            string sql = $"UPDATE {safeTable} SET {string.Join(", ", assignments)} WHERE [Id] = @Id";

            var parameters = new Dictionary<string, object?>();
            foreach (var p in properties)
                parameters["@" + p.Name] = p.GetValue(entity);
            parameters["@Id"] = id;

            return new SqlCommandData { Sql = sql, Parameters = parameters };
        }

        public static SqlCommandData BuildDelete(string tableName, int id)
        {
            string safeTable = SqlIdentifierValidator.Escape(tableName);
            string sql = $"DELETE FROM {safeTable} WHERE [Id] = @Id";
            return new SqlCommandData
            {
                Sql = sql,
                Parameters = new Dictionary<string, object?> { ["@Id"] = id }
            };
        }
    }
}