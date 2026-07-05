using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Dapper;

namespace FlowerBI;

public interface IFilterParameters
{
    string this[Filter filter] { get; }
}

public class DictionaryFilterParameters : IFilterParameters
{
    public Dictionary<Filter, string> Names { get; } = new Dictionary<Filter, string>();

    public Dictionary<string, object> Values { get; } = new Dictionary<string, object>();

    public string this[Filter filter]
    {
        get
        {
            if (!Names.TryGetValue(filter, out var name))
            {
                Names[filter] = name = $"@filter{Names.Count}";
                Values.Add(name, filter.Value);
            }

            return name;
        }
    }
}

public class NullFilterParameters : IFilterParameters
{
    public string this[Filter filter] => string.Empty;

    public static readonly IFilterParameters Singleton = new NullFilterParameters();
}

public class EmbeddedFilterParameters(ISqlFormatter sql) : IFilterParameters
{
    public string this[Filter filter] =>
        filter.Value is string str ? $"'{str}'"
        : filter.Value is DateTime dt ? $"'{dt:yyyy-MM-dd}'"
        : filter.Value is bool b ? sql.Bool(b)
        : $"{filter.Value}";
}

public class DapperFilterParameters(ISqlFormatter sql) : IFilterParameters
{
    public DynamicParameters DapperParams { get; } = new DynamicParameters();

    private readonly Dictionary<Filter, string> _names = new Dictionary<Filter, string>();

    private static string FormatValue(object val) =>
        val is string s ? s
        : val is IEnumerable list ? string.Join(", ", list.Cast<object>())
        : val?.ToString();

    public override string ToString() =>
        string.Join(", ", _names.Select(x => $"{x.Value} = {FormatValue(x.Key.Value)}"));

    private bool TryGetSafeLiteral(object val, out string literal)
    {
        if (val is int or long or short or decimal or float or double)
        {
            literal = $"{val}";
            return true;
        }

        if (val is bool b)
        {
            literal = sql.Bool(b);
            return true;
        }

        // Any non-string sequence (e.g. int[], object[]) of safe values can be embedded
        // as a SQL list literal, avoiding provider-specific list-parameter expansion.
        if (val is not string && val is IEnumerable seq)
        {
            var parts = new List<string>();
            foreach (var item in seq)
            {
                if (TryGetSafeLiteral(item, out var part))
                {
                    parts.Add(part);
                }
                else
                {
                    literal = string.Empty;
                    return false;
                }
            }

            literal = $"({string.Join(", ", parts)})";
            return true;
        }

        literal = string.Empty;
        return false;
    }

    public string this[Filter filter]
    {
        get
        {
            // Numeric and boolean values (and lists of) are not a SQL injection risk,
            // while embedding them as constants can help the DB query planner match to
            // filtered or indexed views etc.
            if (TryGetSafeLiteral(filter.Value, out var literal))
            {
                return literal;
            }

            if (!_names.TryGetValue(filter, out var name))
            {
                var plainName = $"filter{_names.Count}";
                _names[filter] = name = $"@{plainName}";
                DapperParams.Add(plainName, filter.Value);
            }

            return name;
        }
    }
}
