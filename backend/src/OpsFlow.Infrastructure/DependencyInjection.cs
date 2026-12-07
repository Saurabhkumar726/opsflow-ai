using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Features.Auth.Interfaces;
using OpsFlow.Application.Features.Sla.Interfaces;
using OpsFlow.Domain.Entities;
using OpsFlow.Infrastructure.Auth;
using OpsFlow.Infrastructure.Persistence;
using OpsFlow.Infrastructure.Services;
using OpsFlow.Infrastructure.Sla;

namespace OpsFlow.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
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
        services.AddHostedService<SlaMonitorHostedService>();

        return services;
    }
}
