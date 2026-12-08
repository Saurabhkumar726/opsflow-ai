using Hangfire;
using Hangfire.SqlServer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Features.AI.Interfaces;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Application.Features.Sla.Interfaces;
using OpsFlow.Application.Features.Workflows.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.AI;
using OpsFlow.Infrastructure.AI.Tools;
using OpsFlow.Infrastructure.Auth;
using OpsFlow.Infrastructure.Caching;
using OpsFlow.Infrastructure.Jobs;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.Infrastructure.Services;
using OpsFlow.Infrastructure.Sla;
using OpsFlow.Infrastructure.Workflows;

namespace OpsFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        bool useInMemoryJobs = false)
    {
        services.AddSingleton<IDateTimeProvider, SystemDateTimeProvider>();
        services.AddScoped<ICurrentTenantService, CurrentTenantService>();
        services.AddSingleton<IFileStorageService, LocalFileStorageService>();

        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Server=SAURABH\\SQLEXPRESS;Database=OpsFlowAI;Trusted_Connection=True;TrustServerCertificate=True;";

        services.AddDbContext<OpsFlowDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
                sqlOptions.MigrationsAssembly(typeof(OpsFlowDbContext).Assembly.FullName)));

        services.AddScoped<IApplicationDbContext>(sp => sp.GetRequiredService<OpsFlowDbContext>());

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IEmailService, LoggingEmailService>();
        services.AddHttpClient<IGoogleAuthService, GoogleAuthService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<ISlaService, SlaService>();
        services.AddScoped<IWorkflowEngine, WorkflowEngine>();
        services.AddHostedService<SlaMonitorHostedService>();

        var redisConnection = configuration.GetConnectionString("Redis");
        if (!string.IsNullOrWhiteSpace(redisConnection))
        {
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "opsflow:";
            });
        }
        else
        {
            services.AddDistributedMemoryCache();
        }
        services.AddSingleton<ICacheService, DistributedCacheService>();

        services.AddHangfire(config =>
        {
            config.SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
                  .UseSimpleAssemblyNameTypeSerializer()
                  .UseRecommendedSerializerSettings();

            if (useInMemoryJobs)
            {
                config.UseInMemoryStorage();
            }
            else
            {
                config.UseSqlServerStorage(connectionString, new SqlServerStorageOptions
                {
                    PrepareSchemaIfNecessary = true,
                    QueuePollInterval = TimeSpan.FromSeconds(15)
                });
            }
        });

        if (!useInMemoryJobs)
        {
            services.AddHangfireServer(options => options.WorkerCount = 2);
        }

        services.AddScoped<IBackgroundJobDispatcher, HangfireJobDispatcher>();
        services.AddScoped<SlaEvaluationJob>();
        services.AddScoped<RefreshTokenCleanupJob>();

        services.Configure<AiOptions>(configuration.GetSection(AiOptions.SectionName));
        services.AddHttpClient<ILlmClient, ConfigurableLlmClient>();
        services.AddHttpClient<IEmbeddingService, ConfigurableEmbeddingService>();
        services.AddScoped<ITicketIntelligenceService, TicketIntelligenceService>();
        services.AddScoped<IRagService, HybridRagService>();
        services.AddScoped<IAgentTool, SearchKnowledgeTool>();
        services.AddScoped<IAgentTool, LookupTicketTool>();
        services.AddScoped<IAgentTool, ListApprovalsTool>();
        services.AddScoped<IAgentTool, AddTicketNoteTool>();
        services.AddScoped<IAgentOrchestrator, AgentOrchestrator>();
        services.AddSingleton<IAiGuardrailService, AiGuardrailService>();

        return services;
    }
}
