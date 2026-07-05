// #define STOP_DOCKER_POSTGRES

using System;
using System.Data;
using System.Diagnostics;
using System.Threading;
using Dapper;
using Npgsql;

namespace FlowerBI.Engine.Tests;

public sealed class PostgresFixture : IDisposable
{
    public Func<IDbConnection> Db { get; }

    private static string VersionString => Environment.Version.ToString().Replace('.', '_');

    private static readonly string _containerName = $"FlowerBITestPostgres{VersionString}";
    private const string _password = "Str0ngPa$$w0rd";
    private static readonly int _port = 54320 + Environment.Version.Major;

    public PostgresFixture()
    {
        // If the container already exists (e.g. from a previous run) this fails
        // harmlessly and we reuse the running instance below.
        Docker(
            string.Join(
                " ",
                [
                    "run",
                    "--name",
                    _containerName,
                    "-e",
                    $"\"POSTGRES_PASSWORD={_password}\"",
                    "-p",
                    $"{_port}:5432",
                    "-d",
                    "postgres:16",
                ]
            )
        );

        Db = () => new NpgsqlConnection(ConnectionString);

        WaitForServerThenResetSchema();

        using var db = Db();
        db.Execute(PostgresScripts.SetupTestingDb);
    }

    private string ConnectionString =>
        $"Host=localhost;Port={_port};Username=postgres;Password={_password};Database=postgres";

    private void WaitForServerThenResetSchema()
    {
        const int attempts = 100;

        for (var i = 1; i <= attempts; i++)
        {
            try
            {
                using var db = Db();
                db.Execute(
                    """
                    DROP SCHEMA IF EXISTS "Testing" CASCADE;
                    CREATE SCHEMA "Testing";
                    """
                );
                return;
            }
            catch (Exception x) when (i < attempts)
            {
                Debug.WriteLine($"Retrying soon due to {x.GetBaseException().Message}");
                Thread.Sleep(1000);
            }
        }
    }

    public void Dispose()
    {
#if STOP_DOCKER_POSTGRES
        Docker($"kill {_containerName}");
        Docker($"rm {_containerName}");
#endif
    }

    private static void Docker(string cmd)
    {
        using var proc = Process.Start(
            new ProcessStartInfo
            {
                FileName = "docker",
                Arguments = cmd,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            }
        );

        var stdout = proc.StandardOutput.ReadToEnd();
        var stderr = proc.StandardError.ReadToEnd();

        Debug.WriteLine(stdout);
        Debug.WriteLine(stderr);

        proc.WaitForExit();
    }
}
