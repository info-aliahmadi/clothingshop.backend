using Hydra.Kernel.Setting.Interface;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Hydra.Infrastructure.Setting;

public static class SettingRegistration
{
    public static void AddFeatureSetting<TContract, TService>(this IServiceCollection services)
        where TContract : class
        where TService : class, TContract, ISettingInitializer
    {
        services.AddScoped<TService>();
        services.AddScoped<TContract>(sp => sp.GetRequiredService<TService>());
        services.AddScoped<ISettingInitializer>(sp => sp.GetRequiredService<TService>());
    }
}

// A single scope shares the settings cache. First reads also work in the installer and test hosts.
public sealed class SettingInitializer(IServiceScopeFactory scopes) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        await using var scope = scopes.CreateAsyncScope();
        foreach (var setting in scope.ServiceProvider.GetServices<ISettingInitializer>())
            await setting.InitializeAsync(cancellationToken);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
