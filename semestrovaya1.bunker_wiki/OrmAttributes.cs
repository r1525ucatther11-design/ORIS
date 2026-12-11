using System;

[AttributeUsage(AttributeTargets.Class)]
public class TableAttribute : Attribute
{
    public string Name { get; }
    public TableAttribute(string name) => Name = name;
}

[AttributeUsage(AttributeTargets.Property)]
public class ColumnAttribute : Attribute
{
    public string Name { get; }
    public bool IsPrimaryKey { get; }
    public ColumnAttribute(string name, bool isPrimaryKey = false)
    {
        Name = name;
        IsPrimaryKey = isPrimaryKey;
    }
}