using System.Globalization;
using System.Reflection;

namespace MiniHttpServer.ORM
{
    public static class EntityMapper
    {
        public static PropertyInfo[] GetWritableProperties<T>()
        {
            return typeof(T)
                .GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite && p.SetMethod?.IsPublic == true)
                .ToArray();
        }

        public static void MapReaderRow<T>(
            T entity,
            PropertyInfo[] properties,
            Dictionary<string, int> columns,
            Func<int, object> getValue,
            Func<int, bool> isNull)
            where T : class
        {
            foreach (PropertyInfo property in properties)
            {
                if (!columns.TryGetValue(property.Name, out int ordinal))
                    continue;

                if (isNull(ordinal))
                {
                    if (!property.PropertyType.IsValueType ||
                        Nullable.GetUnderlyingType(property.PropertyType) != null)
                    {
                        property.SetValue(entity, null);
                    }
                    continue;
                }

                object value = getValue(ordinal);
                Type targetType =
                    Nullable.GetUnderlyingType(property.PropertyType)
                    ?? property.PropertyType;

                object converted =
                    targetType.IsInstanceOfType(value)
                        ? value
                        : targetType.IsEnum
                            ? Enum.ToObject(targetType, value)
                            : Convert.ChangeType(
                                value,
                                targetType,
                                CultureInfo.InvariantCulture);

                property.SetValue(entity, converted);
            }
        }
    }
}