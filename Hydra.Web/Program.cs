using Hydra.Common.Api.Jobs;
using Hydra.Infrastructure.Configuration;
using Hydra.Infrastructure.Logs;
using Hydra.Order.Api.Jobs;
using Serilog;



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
