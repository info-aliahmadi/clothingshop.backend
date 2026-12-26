using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Npgsql;

namespace Hydra.IntegrationTests.Infrastructure;

internal sealed class LocalPostgres(string bin) : IAsyncDisposable
{
    private static string Executable(string name) => OperatingSystem.IsWindows() ? name + ".exe" : name;

    public static string FindBin()
    {
        var configured = Environment.GetEnvironmentVariable("HYDRA_TEST_PG_BIN");
        var standard = OperatingSystem.IsWindows()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PostgreSQL", "18", "bin")
            : "/usr/lib/postgresql/18/bin";
        var path = Environment.GetEnvironmentVariable("PATH") ?? "";
        string[] candidates = string.IsNullOrWhiteSpace(configured)
            ? [standard, .. path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)]
            : [configured];
        return candidates.FirstOrDefault(dir =>
            File.Exists(Path.Combine(dir, Executable("initdb"))) &&
            File.Exists(Path.Combine(dir, Executable("pg_ctl"))))
            ?? throw new InvalidOperationException(
                "Install PostgreSQL server tools or set HYDRA_TEST_PG_BIN to the directory containing initdb and pg_ctl.");
    }

    private readonly string root = Directory.CreateTempSubdirectory("hydra-pg-").FullName;
    private string Data => Path.Combine(root, "data");

    public async Task<string> StartAsync()
    {
        var password = Guid.NewGuid().ToString("N");
        var file = Path.Combine(root, "password");
        await File.WriteAllTextAsync(file, password + "\n");
        await RunAsync("initdb", "-D", Data, "-U", "hydra_test", "-A", "scram-sha-256",
            "--pwfile=" + file, "-E", "UTF8", "--locale=C");
        File.Delete(file);

        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();

        await RunAsync("pg_ctl", "-D", Data, "-l", Path.Combine(root, "postgres.log"),
            "-o", $"-h 127.0.0.1 -p {port}", "-w", "start");
        return new NpgsqlConnectionStringBuilder
        {
            Host = "127.0.0.1", Port = port, Username = "hydra_test",
            Password = password, Database = "postgres"
        }.ConnectionString;
    }

    private async Task RunAsync(string executable, params string[] args)
    {
        var start = new ProcessStartInfo(Path.Combine(bin, Executable(executable)))
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true
        };
        foreach (var arg in args)
            start.ArgumentList.Add(arg);

        using var process = Process.Start(start)!;
        var errors = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"{executable} failed ({process.ExitCode}): {await errors}");
    }

    public async ValueTask DisposeAsync()
    {
        if (File.Exists(Path.Combine(Data, "postmaster.pid")))
            await RunAsync("pg_ctl", "-D", Data, "-m", "fast", "-w", "stop");
        Directory.Delete(root, recursive: true);
    }
}
