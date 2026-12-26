using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Hydra.Kernel.Extension
{
    /// <summary>
    /// Extension method for converting a generic list to grid report data
    /// </summary>
    public static class GridReportExtension
    {
        /// <summary>
        /// Converts a generic list to grid report data with columns, headers, and values
        /// </summary>
        /// <typeparam name="T">The type of items in the list</typeparam>
        /// <param name="source">The source list to convert</param>
        /// <returns>GridReportData containing columns, headers, and rows</returns>
        public static GridReportData ToGridReportData<T>(this IEnumerable<T> source)
        {
            try
            {
                if (source == null)
                    return new GridReportData
                    {
                        Columns = new List<ColumnInfo>(),
                        Rows = new List<Dictionary<string, object>>()
                    };

                var items = source.ToList();
                if (!items.Any())
                    return new GridReportData
                    {
                        Columns = new List<ColumnInfo>(),
                        Rows = new List<Dictionary<string, object>>()
                    };

                var type = typeof(T);
                var properties = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                    .Where(p => p.CanRead && !IsComplexType(p.PropertyType))
                    .ToList();

                var columns = new List<ColumnInfo>();

                foreach (var property in properties)
                {
                    var columnName = property.Name;

                    // Get DisplayName and Order from Display attribute
                    var displayAttribute = property.GetCustomAttribute<DisplayAttribute>();

                    string header;
                    if (displayAttribute != null)
                    {
                        // Use GetName() to resolve resource if ResourceType is specified
                        // GetName() automatically handles ResourceType and returns the localized value
                        try
                        {
                            header = displayAttribute.GetName() ?? "";
                        }
                        catch (Exception)
                        {
                            header = "";
                        }

                        // If GetName() returns null or empty (resource not found), fallback to Name property
                        if (string.IsNullOrEmpty(header))
                        {
                            header = displayAttribute.Name ?? property.Name;
                        }
                    }
                    else
                    {
                        header = property.Name;
                    }

                    var order = displayAttribute?.Order ?? int.MaxValue; // If no Order specified, put at the end

                    columns.Add(new ColumnInfo
                    {
                        Column = columnName,
                        Header = header,
                        Order = order
                    });
                }

                // Sort columns by Order
                columns = columns.OrderBy(c => c.Order).ToList();

                var rows = new List<Dictionary<string, object>>();

                foreach (var item in items)
                {
                    var row = new Dictionary<string, object>();
                    foreach (var property in properties)
                    {
                        var value = property.GetValue(item);
                        row[property.Name] = value ?? DBNull.Value;
                    }
                    rows.Add(row);
                }

                return new GridReportData
                {
                    Columns = columns,
                    Rows = rows
                };
            }
            catch (Exception)
            {
                return new GridReportData
                {
                    Columns = new List<ColumnInfo>(),
                    Rows = new List<Dictionary<string, object>>()
                };
            }
        }

        /// <summary>
        /// Checks if a type is a complex type (not a simple value type or string)
        /// </summary>
        private static bool IsComplexType(Type type)
        {
            if (type == null)
                return true;

            // Handle nullable types
            var underlyingType = Nullable.GetUnderlyingType(type);
            if (underlyingType != null)
                type = underlyingType;

            // Simple types
            if (type.IsPrimitive || type == typeof(string) || type == typeof(DateTime) ||
                type == typeof(DateTimeOffset) || type == typeof(TimeSpan) ||
                type == typeof(Guid) || type == typeof(decimal) || type.IsEnum)
                return false;

            // Collections
            if (type.IsArray || type.IsGenericType &&
                (type.GetGenericTypeDefinition() == typeof(IEnumerable<>) ||
                 type.GetGenericTypeDefinition() == typeof(ICollection<>) ||
                 type.GetGenericTypeDefinition() == typeof(List<>)))
                return true;

            // Complex types (classes, structs that are not simple)
            return !type.IsValueType;
        }
    }

    /// <summary>
    /// Data structure for grid report containing columns and rows
    /// </summary>
    public class GridReportData
    {
        /// <summary>
        /// List of column information (Column name and Header)
        /// </summary>
        public List<ColumnInfo> Columns { get; set; } = new List<ColumnInfo>();

        /// <summary>
        /// List of rows, each row is a dictionary with column name as key and value as object
        /// </summary>
        public List<Dictionary<string, object>> Rows { get; set; } = new List<Dictionary<string, object>>();
    }

    /// <summary>
    /// Column information containing column name, display header, and order
    /// </summary>
    public class ColumnInfo
    {
        /// <summary>
        /// Column name (property name), e.g., "Id"
        /// </summary>
        public string Column { get; set; }

        /// <summary>
        /// Column header (DisplayName from Display attribute or property name), e.g., "شناسه"
        /// </summary>
        public string Header { get; set; }

        /// <summary>
        /// Column order (Order from Display attribute, or int.MaxValue if not specified)
        /// </summary>
        public int Order { get; set; }
    }
}

