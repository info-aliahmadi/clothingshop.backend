using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hydra.Infrastructure.ModuleExtension
{
    public interface IModule
    {
        IServiceCollection RegisterModules(IServiceCollection builder, IConfiguration? configuration = null);
        IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoints);
    }
}
