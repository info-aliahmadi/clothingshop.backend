using System.Text.Json;


namespace Hydra.Kernel.GeneralModels
{
    public class GridDataBound
    {
        public int PageIndex { get; set; }
        public int PageSize { get; set; }

        private string _sorting;
        public string Sorting { get; set; }
        private List<Sort>? SortingList => !string.IsNullOrEmpty(Sorting)
           ? JsonSerializer.Deserialize<List<Sort>>(Sorting)
           : new List<Sort>();

        public string GlobalFilter { get; set; }

        public string Filters { get; set; }

        public List<Filter> FiltersList => !string.IsNullOrEmpty(Filters)
             ? JsonSerializer.Deserialize<List<Filter>>(Filters) ?? new List<Filter>() : new List<Filter>();
        public void RemoveFilter(string fieldName)
        {
            var filtersList = FiltersList.ToList(); // Create a copy of the current list
            if (filtersList.Any(x => x.id.Equals(fieldName.ToLower(), StringComparison.OrdinalIgnoreCase)))
            {
                var index = filtersList.FindIndex(x => x.id.Equals(fieldName.ToLower(), StringComparison.OrdinalIgnoreCase));
                filtersList.RemoveAt(index);

                // Update the Filters string property with the modified list
                Filters = JsonSerializer.Serialize(filtersList);
            }
        }
        public void AddFilter(Filter filter)
        {
            var filtersList = FiltersList.ToList(); // Create a copy of the current list
            filtersList.Add(filter);

            // Update the Filters string property with the modified list
            Filters = JsonSerializer.Serialize(filtersList);
        }
        public List<(string condition, object[] values)> Conditions => FiltersList.Any() ? FiltersList.Select(a => a.Condition).ToList() : new List<(string condition, object[] values)>();
        public List<string>? Orders => SortingList.Any() ? SortingList?.Select(a => a.Order).ToList() : new List<string>();
    }
    public class Filter
    {
        private string Id; // Private backing field

        public string id // Public property
        {
            get
            {
                return Id; // Returns the value of the backing field
            }
            set
            {
                Id = value.ToLower(); // Assigns the incoming value to the backing field
            }
        }

        public string type { get; set; }

        public string operation { get; set; }

        public object value { get; set; }

        public (string condition, object[] values) Condition
        {
            get
            {
                switch (operation)
                {
                    case FilterOperation.Equals:
                        if (type == "date" || type == "dateTime")
                        {
                            var fromDateValue = ParseObjectDate(value);
                            var toDateValue = ParseObjectDate(value, true);
                            DateTime fromDate = new DateTime(fromDateValue.Year, fromDateValue.Month, fromDateValue.Day, 0, 0, 0, DateTimeKind.Utc);
                            DateTime toDate = new DateTime(toDateValue.Year, toDateValue.Month, toDateValue.Day, 0, 0, 0, DateTimeKind.Utc);
                            return (id + " >= @0 AND " + id + " < @1", [fromDate, toDate]);
                        }
                        return (id + " == \"" + value + "\"", []);
                    case FilterOperation.NotEquals:
                        return (id + " != \"" + value + "\"", []);
                    case FilterOperation.Contains:
                        return (id + ".Contains(\"" + value + "\")", []);
                    case FilterOperation.NotContains:
                        return ("!" + id + ".Contains(@0)", [value]);
                    case FilterOperation.StartsWith:
                        return (id + ".StartsWith(\"" + value + "\")", []);
                    case FilterOperation.EndsWith:
                        return (id + ".EndsWith(\"" + value + "\")", []);
                    case FilterOperation.GreaterThan:
                        if (type == "date" || type == "dateTime")
                        {
                            // for increase performance and let sql server using Index in the field, we don't use cast or trancate the time
                            var dateValue = ParseObjectDate(value);
                            DateTime fromDate = new DateTime(dateValue.Year, dateValue.Month, dateValue.Day, 0, 0, 0, DateTimeKind.Utc);
                            return (id + " > @0", [fromDate]);
                        }
                        return (id + " > \"" + value + "\"", []);

                    case FilterOperation.GreaterThanOrEqual:
                    case FilterOperation.GreaterThanOrEqualTo:
                        if (type == "date" || type == "dateTime")
                        {
                            var dateValue = ParseObjectDate(value);
                            DateTime fromDate = new DateTime(dateValue.Year, dateValue.Month, dateValue.Day, 0, 0, 0, DateTimeKind.Utc);
                            return (id + " >= @0", [fromDate]);
                        }
                        return (id + " >= \"" + value + "\"", []);
                    case FilterOperation.LessThan:
                        if (type == "date" || type == "dateTime")
                        {
                            // for increase performance and let sql server using Index in the field, we don't use cast or trancate the time
                            var dateValue = ParseObjectDate(value, true);
                            DateTime fromDate = new DateTime(dateValue.Year, dateValue.Month, dateValue.Day, 0, 0, 0, DateTimeKind.Utc);
                            return (id + " < @0", [fromDate]);
                        }
                        return (id + " < \"" + value + "\"", []);
                    case FilterOperation.LessThanOrEqual:
                    case FilterOperation.LessThanOrEqualTo:
                        if (type == "date" || type == "dateTime")
                        {
                            // for increase performance and let sql server using Index in the field, we don't use cast or trancate the time
                            var dateValue = ParseObjectDate(value, true);
                            DateTime fromDate = new DateTime(dateValue.Year, dateValue.Month, dateValue.Day, 0, 0, 0, DateTimeKind.Utc);
                            return (id + " <= @0", [fromDate]);
                        }
                        return (id + " <= \"" + value + "\"", []);
                    case FilterOperation.IsNull:
                        return (id + " = NULL", []);
                    case FilterOperation.IsNotNull:
                        return (id + " != NULL", []);
                    case FilterOperation.IsEmpty:
                        return (id + " = ''", []);
                    case FilterOperation.IsNotEmpty:
                        return (id + " != ''", []);
                    case FilterOperation.Between:
                        {
                            if (value.GetType() == typeof(JsonElement))
                            {
                                var valueArray = JsonSerializer.Deserialize<string[]>(value.ToString());
                                NormalizeDateDigits(valueArray);
                                (string condition, object[] values) betweenResult = !string.IsNullOrEmpty(valueArray[0]) ? !string.IsNullOrEmpty(valueArray[1]) ?
                                                                                        (id + " >= @0 AND " + id + " <= @1", [valueArray[0], valueArray[1]]) :
                                                                                        (id + " >= @0", [valueArray[0]]) :
                                                !string.IsNullOrEmpty(valueArray[1]) ?
                                                 (id + " <= @0", [valueArray[1]]) : ("", []);
                                return betweenResult;
                            }
                            return (id + " <= \"" + value + "\"", []);
                        }
                    case FilterOperation.BetweenInclusive:
                        {
                            if (value.GetType() == typeof(JsonElement))
                            {
                                var valueArray = JsonSerializer.Deserialize<string[]>(value.ToString());
                                NormalizeDateDigits(valueArray);
                                (string condition, object[] values) betweenInResult = !string.IsNullOrEmpty(valueArray[0]) && !string.IsNullOrEmpty(valueArray[1]) ?
                                                        (id + " < @0 OR " + id + " > @1", [valueArray[0], valueArray[1]]) : ("", []);
                                return betweenInResult;
                            }
                            return (id + " <= \"" + value + "\"", []);
                        }
                    case FilterOperation.LessThanField:
                        return (id + " < " + value, []);
                    case FilterOperation.GreaterThanField:
                        return (id + " > " + value, []);
                    case FilterOperation.LessThanOrEqualToField:
                        return (id + " <= " + value, []);
                    case FilterOperation.GreaterThanOrEqualToField:
                        return (id + " >= " + value, []);
                    case FilterOperation.EqualField:
                        return (id + " == " + value, []);
                    case FilterOperation.NotEqualField:
                        return (id + " != " + value, []);
                    default:
                        return (id + ".Contains(\"" + value + "\")", []);
                }
            }

        }
        /// <summary>
        /// 
        /// </summary>
        /// <param name="dateString"></param>
        /// <returns></returns>
        private (int Year, int Month, int Day) ParseObjectDate(object? dateString, bool addDay = false)
        {
            if (dateString == null)
                return (0, 0, 0);
            var valueString = ((JsonElement)dateString).GetString();

            if (string.IsNullOrEmpty(valueString))
                return (0, 0, 0);

            var parts = ToLatinDigits(valueString).Split(new[] { '/', '-', 'T', ' ', ':' }, StringSplitOptions.RemoveEmptyEntries);
            var year = int.Parse(parts[0]);
            var month = int.Parse(parts[1]);
            var day = int.Parse(parts[2]);
            DateTime datetimer = new DateTime(year, month, day, 0, 0, 0, DateTimeKind.Utc);

            if (addDay)
                datetimer = datetimer.AddDays(1);

            return (datetimer.Year, datetimer.Month, datetimer.Day);
        }

        private void NormalizeDateDigits(string[]? values)
        {
            if (values == null || (type != "date" && type != "dateTime"))
                return;

            for (var i = 0; i < values.Length; i++)
            {
                if (!string.IsNullOrEmpty(values[i]))
                    values[i] = ToLatinDigits(values[i]);
            }
        }

        /// <summary>
        /// Persian (۰-۹) and Arabic-Indic (٠-٩) digits are not accepted by int.Parse.
        /// </summary>
        private static string ToLatinDigits(string value)
        {
            var buffer = value.ToCharArray();
            for (var i = 0; i < buffer.Length; i++)
            {
                var c = buffer[i];
                if (c >= '\u06F0' && c <= '\u06F9')
                    buffer[i] = (char)('0' + (c - '\u06F0'));
                else if (c >= '\u0660' && c <= '\u0669')
                    buffer[i] = (char)('0' + (c - '\u0660'));
            }

            return new string(buffer);
        }
    }

    public class Sort
    {
        public string id { get; set; }

        public bool desc { get; set; }

        public string Order
        {
            get
            {
                return id + (desc == true ? " DESC" : " ASC");
            }
        }
    }
    public static class FilterOperation
    {
        public const string Equals = "equals";
        public const string NotEquals = "notEquals";
        public const string Contains = "contains";
        public const string NotContains = "notContains";
        public const string StartsWith = "startsWith";
        public const string EndsWith = "endsWith";
        public const string GreaterThan = "greaterThan";
        public const string GreaterThanOrEqual = "greaterThanOrEqual";
        public const string GreaterThanOrEqualTo = "greaterThanOrEqualTo";
        public const string LessThan = "lessThan";
        public const string LessThanOrEqual = "lessThanOrEqual";
        public const string LessThanOrEqualTo = "lessThanOrEqualTo";
        public const string Between = "between";
        public const string BetweenInclusive = "betweenInclusive";
        public const string In = "in";
        public const string NotIn = "notIn";
        public const string IsNull = "empty";
        public const string IsNotNull = "notEmpty";
        public const string IsEmpty = "isEmpty";
        public const string IsNotEmpty = "isNotEmpty";
        public const string LessThanField = "lessThanField";
        public const string GreaterThanField = "greaterThanField";
        public const string EqualField = "equalsField";
        public const string NotEqualField = "notEqualsField";
        public const string LessThanOrEqualToField = "lessThanOrEqualToField";
        public const string GreaterThanOrEqualToField = "greaterThanOrEqualToField";
    }
}
