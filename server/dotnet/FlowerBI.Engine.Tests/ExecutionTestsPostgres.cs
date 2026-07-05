using System;
using System.Data;
using Xunit;

namespace FlowerBI.Engine.Tests;

public class ExecutionTestsPostgres(PostgresFixture Fixture)
    : ExecutionTests,
        IClassFixture<PostgresFixture>
{
    protected override Func<IDbConnection> Db => Fixture.Db;

    protected override ISqlFormatter Formatter => new PostgresFormatter();
}
