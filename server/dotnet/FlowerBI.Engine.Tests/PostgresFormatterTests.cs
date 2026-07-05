namespace FlowerBI.Engine.Tests;

using FluentAssertions;
using Xunit;

public class PostgresFormatterTests
{
    private readonly PostgresFormatter _sql = new();

    [Fact]
    public void Identifier_UsesDoubleQuotesToPreserveCasing()
    {
        _sql.Identifier("Invoice").Should().Be("\"Invoice\"");
    }

    [Fact]
    public void IdentifierPair_QuotesBothParts()
    {
        _sql.IdentifierPair("Testing", "Invoice").Should().Be("\"Testing\".\"Invoice\"");
    }

    [Fact]
    public void SkipAndTake_UsesLimitOffset()
    {
        _sql.SkipAndTake(5, 10).Should().Be("limit 10 offset 5");
    }

    [Fact]
    public void Conditional_UsesCaseExpressionBecausePostgresHasNoIif()
    {
        _sql.Conditional("a > b", "a", "b").Should().Be("case when a > b then a else b end");
    }

    [Fact]
    public void CastToFloat_UsesDoublePrecision()
    {
        _sql.CastToFloat("x").Should().Be("cast(x as double precision)");
    }
}
