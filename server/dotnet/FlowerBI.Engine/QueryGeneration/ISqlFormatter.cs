namespace FlowerBI;

public interface ISqlFormatter
{
    string Identifier(string name);
    string EscapedIdentifierPair(string id1, string id2);
    string SkipAndTake(long skip, int take);
    string Conditional(string predExpr, string thenExpr, string elseExpr);
    string CastToFloat(string valueExpr);

    // Boolean literal. Most dialects accept 1/0 for bit columns; Postgres requires
    // true/false for its native boolean type.
    string Bool(bool value) => value ? "1" : "0";

    // A single "ordinal direction" term for an ORDER BY clause. Postgres orders NULLs
    // last on ascending / first on descending by default, the opposite of SQL Server and
    // SQLite (which treat NULL as the lowest value), so it overrides this to match.
    string OrderByTerm(int ordinal, bool descending) =>
        $"{ordinal} {(descending ? "desc" : "asc")}";
}

public class NullSqlFormatter : ISqlFormatter
{
    public string CastToFloat(string valueExpr) => string.Empty;

    public string Conditional(string predExpr, string thenExpr, string elseExpr) => string.Empty;

    public string EscapedIdentifierPair(string id1, string id2) => string.Empty;

    public string Identifier(string name) => string.Empty;

    public string SkipAndTake(long skip, int take) => string.Empty;

    public static readonly ISqlFormatter Singleton = new NullSqlFormatter();
}

public static class SqlFormatterExtensions
{
    public static string IdentifierPair(this ISqlFormatter sql, string id1, string id2) =>
        sql.EscapedIdentifierPair(sql.Identifier(id1), sql.Identifier(id2));
}

public class SqlServerFormatter : ISqlFormatter
{
    public string Identifier(string name) => $"[{name}]";

    public string EscapedIdentifierPair(string id1, string id2) => $"{id1}.{id2}";

    public string SkipAndTake(long skip, int take) =>
        @$"
            offset {skip} rows
            fetch next {take} rows only";

    public string Conditional(string predExpr, string thenExpr, string elseExpr) =>
        $"iif({predExpr}, {thenExpr}, {elseExpr})";

    public string CastToFloat(string valueExpr) => $"cast({valueExpr} as float)";
}

public class SqlLiteFormatter : ISqlFormatter
{
    public string Identifier(string name) => $"[{name}]";

    public string EscapedIdentifierPair(string id1, string id2) => $"{id1}.{id2}";

    public string SkipAndTake(long skip, int take) => $"limit {take} offset {skip}";

    public string Conditional(string predExpr, string thenExpr, string elseExpr) =>
        $"iif({predExpr}, {thenExpr}, {elseExpr})";

    public string CastToFloat(string valueExpr) => $"cast({valueExpr} as real)";
}

public class PostgresFormatter : ISqlFormatter
{
    // Postgres folds unquoted identifiers to lower case, so schema/table/column
    // names are double-quoted to preserve the exact casing used in the schema.
    public string Identifier(string name) => $"\"{name}\"";

    public string EscapedIdentifierPair(string id1, string id2) => $"{id1}.{id2}";

    public string SkipAndTake(long skip, int take) => $"limit {take} offset {skip}";

    // Postgres has no iif, so use a standard SQL case expression.
    public string Conditional(string predExpr, string thenExpr, string elseExpr) =>
        $"case when {predExpr} then {thenExpr} else {elseExpr} end";

    public string CastToFloat(string valueExpr) => $"cast({valueExpr} as double precision)";

    public string Bool(bool value) => value ? "true" : "false";

    // Force NULLs to sort as the lowest value (as SQL Server and SQLite do by default)
    // so ordering is consistent across dialects.
    public string OrderByTerm(int ordinal, bool descending) =>
        $"{ordinal} {(descending ? "desc nulls last" : "asc nulls first")}";
}
