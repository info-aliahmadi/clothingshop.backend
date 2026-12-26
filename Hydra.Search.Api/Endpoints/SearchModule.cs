using Hydra.Infrastructure.ModuleExtension;
using Hydra.Search.Api.Handler;
using Hydra.Search.Api.Interfaces;
using Hydra.Search.Api.Services;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Hydra.Search.Api.Endpoints
{
    public class SearchModule : IModule
    {
        private const string API_SCHEMA = "/Search";

        public IServiceCollection RegisterModules(IServiceCollection services, IConfiguration configuration)
        {
            services.AddScoped<IGlobalSearchService, GlobalSearchService>();
            return services;
        }

        public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoints)
        {
            // Auth required by default via MapModulesEndpoints.
            // Per-entity visibility is enforced inside GlobalSearchService via IPermissionChecker.
            endpoints.MapGet(API_SCHEMA + "/Global", SearchHandler.Global);
            return endpoints;
        }
    }
}
