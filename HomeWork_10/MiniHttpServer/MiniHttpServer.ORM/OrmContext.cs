using Microsoft.Data.SqlClient;

namespace MiniHttpServer.ORM
{
    public sealed class OrmContext : IOrmContext
    {
        private readonly string _connectionString;

        public OrmContext(string connectionString)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
            _connectionString = connectionString;
        }

        public async Task<IReadOnlyList<T>> GetAllAsync<T>(
            string tableName,
            CancellationToken cancellationToken = default)
            where T : class, new()
        {
            string sql = SqlCommandBuilder.BuildSelectAll(tableName);
            var result = new List<T>();

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new SqlCommand(sql, connection);
            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            var properties = EntityMapper.GetWritableProperties<T>();
            var columns = BuildColumnMap(reader);

            while (await reader.ReadAsync(cancellationToken))
            {
                T entity = new();
                EntityMapper.MapReaderRow(
                    entity,
                    properties,
                    columns,
                    reader.GetValue,
                    reader.IsDBNull);
                result.Add(entity);
            }

            return result;
        }

        public async Task<T?> GetByIdAsync<T>(
            string tableName,
            int id,
            CancellationToken cancellationToken = default)
            where T : class, new()
        {
            string sql = SqlCommandBuilder.BuildSelectById(tableName);

            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@Id", id);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
                return null;

            T entity = new();
            var properties = EntityMapper.GetWritableProperties<T>();
            var columns = BuildColumnMap(reader);

            EntityMapper.MapReaderRow(
                entity,
                properties,
                columns,
                reader.GetValue,
                reader.IsDBNull);

            return entity;
        }

        public async Task<int> InsertAsync<T>(
            string tableName,
            T entity,
            CancellationToken cancellationToken = default)
            where T : class
        {
            var data = SqlCommandBuilder.BuildInsert(tableName, entity);
            return await ExecuteAsync(data, cancellationToken);
        }

        public async Task<int> UpdateAsync<T>(
            string tableName,
            int id,
            T entity,
            CancellationToken cancellationToken = default)
            where T : class
        {
            var data = SqlCommandBuilder.BuildUpdate(tableName, id, entity);
            return await ExecuteAsync(data, cancellationToken);
        }

        public async Task<int> DeleteAsync(
            string tableName,
            int id,
            CancellationToken cancellationToken = default)
        {
            var data = SqlCommandBuilder.BuildDelete(tableName, id);
            return await ExecuteAsync(data, cancellationToken);
        }

        private async Task<int> ExecuteAsync(SqlCommandData data, CancellationToken cancellationToken)
        {
            await using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync(cancellationToken);

            await using var command = new SqlCommand(data.Sql, connection);
            foreach (var kv in data.Parameters)
                command.Parameters.AddWithValue(kv.Key, kv.Value ?? DBNull.Value);

            return await command.ExecuteNonQueryAsync(cancellationToken);
        }

        private static Dictionary<string, int> BuildColumnMap(SqlDataReader reader)
        {
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < reader.FieldCount; i++)
                columns[reader.GetName(i)] = i;
            return columns;
        }
    }
}