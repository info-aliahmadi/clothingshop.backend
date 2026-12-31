using Hydra.Common.Api.Jobs;
using Hydra.Infrastructure.Configuration;
using Hydra.Infrastructure.Logs;
using Hydra.Infrastructure.Security;
using Hydra.Order.Api.Jobs;
using Serilog;



// Installation runs without opening HTTP endpoints, starting jobs or invoking startup migrations.
if (args is ["--initialize-database"])
{
    Environment.ExitCode = await Hydra.Web.Installation.DatabaseCommand.RunAsync();
    return;
}

if (args is ["--initialize-admin"])
{
    Environment.ExitCode = await InitializeAdminCommand.RunAsync();
    return;
}

var testing = false;

try
{
    var builder = WebApplication.CreateBuilder(args);
    testing = builder.Environment.IsEnvironment("Testing");
    if (!testing)
        SerilogStartup.ConfigureLogging();

    builder.Services.ConfigureApplicationServices(builder);

    var app = builder.Build();

    app.ConfigureRequestPipeline();
    app.MapBusinessSettings();

    if (!testing)
    {
        app.UseOrderJobs();
        app.UseDatabaseBackupJobs();
    }

    app.Run();
}
catch (Exception ex) when (ex is not HostAbortedException)
{
    Log.Fatal(ex, "Error during setup! ");
    if (testing)
        throw;
}
finally
{
    Log.CloseAndFlush();
}



public partial class Program { }
