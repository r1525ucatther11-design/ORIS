using System;
using System.Collections.Generic;
using Npgsql;

public class DatabaseContext
{
    private string _connectionString = 
        Environment.GetEnvironmentVariable("DB_CONNECTION") 
        ?? "host=localhost;Username=postgres;Password=1520;Database=bunker_wiki";

    private MiniOrm _orm;

    public DatabaseContext()
    {
        _orm = new MiniOrm(_connectionString);
    }

    public List<Card> GetAllCards()
    {
        return _orm.GetAll<Card>();
    }

    public void AddCard(string title, string category, string description)
    {
        var card = new Card { Title = title, Category = category, Description = description };
        _orm.Insert(card);
    }

    public void UpdateCard(int id, string title, string category, string description)
    {
        var card = new Card { Id = id, Title = title, Category = category, Description = description };
        _orm.Update(card);
    }

    public void DeleteCard(int id)
    {
        _orm.Delete<Card>(id);
    }

    public List<Card> SearchCards(string query)
    {
        return GetAllCards().FindAll(c => c.Title.ToLower().Contains(query.ToLower()));
    }

    public User GetUserByLogin(string login)
    {
        using (var conn = new NpgsqlConnection(_connectionString))
        {
            conn.Open();
            string sql = "SELECT id, login, role FROM users WHERE login = @l";
            using (var cmd = new NpgsqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("l", login);
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new User
                        {
                            Id = reader.GetInt32(0),
                            Login = reader.GetString(1),
                            Role = reader.GetString(2)
                        };
                    }
                }
            }
        }
        return null;
    }

    public List<Category> GetAllCategories()
    {
        var categories = new List<Category>();
        using (var conn = new NpgsqlConnection(_connectionString))
        {
            conn.Open();
            string sql = "SELECT id, name FROM categories ORDER BY id";
            using (var cmd = new NpgsqlCommand(sql, conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    categories.Add(new Category
                    {
                        Id = reader.GetInt32(0),
                        Name = reader.GetString(1)
                    });
                }
            }
        }
        return categories;
    }
}