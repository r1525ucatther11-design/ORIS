using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Npgsql;

public class MiniOrm
{
    private readonly string _connectionString;

    public MiniOrm(string connectionString)
    {
        _connectionString = connectionString;
    }

    private (string tableName, List<(PropertyInfo prop, ColumnAttribute attr)> props) GetMetadata<T>()
    {
        var type = typeof(T);
        var tableAttr = type.GetCustomAttribute<TableAttribute>();
        string tableName = tableAttr?.Name ?? type.Name.ToLower();

        var props = type.GetProperties()
            .Select(p => new { Prop = p, Attr = p.GetCustomAttribute<ColumnAttribute>() })
            .Where(x => x.Attr != null)
            .Select(x => (x.Prop, x.Attr!))
            .ToList();

        return (tableName, props);
    }

    public List<T> GetAll<T>() where T : new()
    {
        var (tableName, props) = GetMetadata<T>();
        var sql = $"SELECT {string.Join(", ", props.Select(p => p.attr.Name))} FROM {tableName}";
        
        var result = new List<T>();
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(sql, conn);
        using var reader = cmd.ExecuteReader();
        
        while (reader.Read())
        {
            var obj = new T();
            for (int i = 0; i < props.Count; i++)
            {
                var val = reader.IsDBNull(i) ? null : reader.GetValue(i);
                props[i].prop.SetValue(obj, val);
            }
            result.Add(obj);
        }
        return result;
    }

    public void Insert<T>(T entity)
    {
        var (tableName, props) = GetMetadata<T>();
        var insertProps = props.Where(p => !p.attr.IsPrimaryKey).ToList();
        
        var cols = string.Join(", ", insertProps.Select(p => p.attr.Name));
        var pars = string.Join(", ", insertProps.Select((_, i) => "@p" + i));
        var sql = $"INSERT INTO {tableName} ({cols}) VALUES ({pars})";

        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(sql, conn);
        for (int i = 0; i < insertProps.Count; i++)
        {
            cmd.Parameters.AddWithValue("p" + i, insertProps[i].prop.GetValue(entity) ?? DBNull.Value);
        }
        cmd.ExecuteNonQuery();
    }

    public void Update<T>(T entity)
    {
        var (tableName, props) = GetMetadata<T>();
        var pkProp = props.FirstOrDefault(p => p.attr.IsPrimaryKey);
        if (pkProp.prop == null) throw new Exception("No primary key defined");

        var updateProps = props.Where(p => !p.attr.IsPrimaryKey).ToList();
        var setClause = string.Join(", ", updateProps.Select((p, i) => $"{p.attr.Name} = @p{i}"));
        var sql = $"UPDATE {tableName} SET {setClause} WHERE {pkProp.attr.Name} = @pk";

        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(sql, conn);
        for (int i = 0; i < updateProps.Count; i++)
        {
            cmd.Parameters.AddWithValue("p" + i, updateProps[i].prop.GetValue(entity) ?? DBNull.Value);
        }
        cmd.Parameters.AddWithValue("pk", pkProp.prop.GetValue(entity)!);
        cmd.ExecuteNonQuery();
    }

    public void Delete<T>(int id)
    {
        var (tableName, props) = GetMetadata<T>();
        var pkProp = props.FirstOrDefault(p => p.attr.IsPrimaryKey);
        if (pkProp.prop == null) throw new Exception("No primary key defined");

        var sql = $"DELETE FROM {tableName} WHERE {pkProp.attr.Name} = @id";
        
        using var conn = new NpgsqlConnection(_connectionString);
        conn.Open();
        using var cmd = new NpgsqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("id", id);
        cmd.ExecuteNonQuery();
    }
}