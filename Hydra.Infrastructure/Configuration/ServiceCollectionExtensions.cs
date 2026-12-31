using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Builder;
using Hydra.Kernel.Data;
using Hydra.Infrastructure.Security;
using Hydra.Infrastructure.Security.RateLimiting;
using Hydra.Infrastructure.Logs;
using Hydra.Infrastructure.localization;
using Hydra.Infrastructure.ServiceRegistrar;
using Hydra.Infrastructure.ModuleExtension;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Hydra.Infrastructure.Notification;
using Microsoft.Extensions.Hosting;
using Hydra.Infrastructure.Scheduler;
using Hydra.Infrastructure.Data;
using Hydra.Kernel.Setting.Interface;
using Serilog;

namespace Hydra.Infrastructure.Configuration
{
    /// <summary>
    /// Represents extensions of IServiceCollection
    /// </summary>
    public static class ServiceCollectionExtensions
    {
        /// <summary>
        /// Add services to the application and configure service provider
        /// </summary>
        /// <param name="services">Collection of service descriptors</param>
        /// <param name="builder">A builder for web applications and services</param>
        public static void ConfigureApplicationServices(this IServiceCollection services,
            WebApplicationBuilder builder)
        {

            if (builder.Environment.IsEnvironment("Testing"))
                services.AddSerilog();
            else
                builder.AddSerilogConfig();

            // Allow large file upload
            builder.WebHost.ConfigureKestrel(serverOptions =>
            {
                serverOptions.Limits.MaxRequestBodySize = null;

            });
            services.AddSingleton<IUploadFileSetting>((serviceProvider) =>
                    builder.Configuration.GetSection("UploadFileSetting").Get<UploadFileSetting>());

            builder.AddDbContextConfig();

            if (builder.Environment.IsProduction())
            {
                builder.AddAutoMigrate();
            }

            services.AddCorsPolicy(builder.Configuration);

            // Configure JSON serialization to handle custom date formats
            services.ConfigureHttpJsonOptions(options =>
            {
                options.SerializerOptions.Converters.Add(new DateTimeJsonConverter());
                options.SerializerOptions.Converters.Add(new NullableDateTimeJsonConverter());
            });

            services.AddAntiforgery();


            services.AddlocalizationConfig();

            // On replaceable hosts point this to a persistent, access-restricted volume.
            var protection = services.AddDataProtection();
            // The installation worker and runtime must decrypt settings across release directories.
            if (builder.Configuration["DataProtection:ApplicationName"] is { Length: > 0 } applicationName)
                protection.SetApplicationName(applicationName);
            var directory = builder.Configuration["DataProtection:KeyDirectory"];
            if (!string.IsNullOrWhiteSpace(directory))
                protection.PersistKeysToFileSystem(new System.IO.DirectoryInfo(directory));

            services.AddServices();

            services.AddNotificationConfig(builder.Configuration);

            //services.AddPaypalConfig(builder.Configuration);

            services.AddIdentityConfig(builder.Configuration);

            services.AddRateLimiterConfig(builder.Configuration);

            // Collect all services from Modules
            services.AddModulesService(builder.Configuration);

            services.AddSignalR();
            services.AddHostedService<ConsoleLogBroadcastService>();

            services.AddScheduler(builder.Configuration);

            services.AddSwaggerGenConfig();

        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="services"></param>
        public static void AddSwaggerGenConfig(this IServiceCollection services)
        {
            // Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
            services.AddEndpointsApiExplorer();
            services.AddSwaggerGen(option =>
            {
                option.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme()
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.ApiKey,
                    Scheme = "Bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "JWT Authorization header using the Bearer scheme. \r\n\r\n Enter 'Bearer' [space] and then your token in the text input below.\r\n\r\nExample: \"Bearer jiuejbhfkuhredjkhbvfd\"",
                });
                option.AddSecurityRequirement(new OpenApiSecurityRequirement
                 {
                    {
                        new OpenApiSecurityScheme
                        {
                           Reference = new OpenApiReference
                           {
                              Type = ReferenceType.SecurityScheme,
                              Id = "Bearer"
                           }
                        },
                        new string[] {}
                     }
                 });
            });
        }



    }

}
