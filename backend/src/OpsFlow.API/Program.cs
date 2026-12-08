using System.Text;
using System.Threading.RateLimiting;
using Hangfire;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpsFlow.API.Authorization;
using OpsFlow.API.Endpoints;
using OpsFlow.API.Hubs;
using OpsFlow.API.Middleware;
using OpsFlow.API.Services;
using OpsFlow.Application;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Application.Features.Notifications.Interfaces;
using OpsFlow.Infrastructure;
using OpsFlow.Infrastructure.Auth;
using OpsFlow.Infrastructure.Jobs;
using OpsFlow.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment.IsEnvironment("Testing"));
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();
builder.Services.AddSignalR();
builder.Services.AddScoped<INotificationService, SignalRNotificationService>();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer();

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((options, jwtOptsAccessor) =>
    {
        var jwtOptions = jwtOptsAccessor.Value;
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = !string.IsNullOrWhiteSpace(jwtOptions.SigningKey),
            IssuerSigningKey = string.IsNullOrWhiteSpace(jwtOptions.SigningKey)
                ? null
                : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var accessToken = context.Request.Query["access_token"];
                var path = context.HttpContext.Request.Path;
                if (!string.IsNullOrEmpty(accessToken) && path.StartsWithSegments("/hubs/notifications"))
                {
                    context.Token = accessToken;
                }
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

var rateLimitPermit = builder.Environment.IsEnvironment("Testing") ? 1000 : 120;
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(http =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = rateLimitPermit,
                Window = TimeSpan.FromMinutes(1),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                QueueLimit = 0
            }));
});

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? ["http://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("OpsFlowWebPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<OpsFlowDbContext>();
    await OpsFlowDbContextSeed.SeedAsync(db);
}

app.UseHttpsRedirection();
app.UseCors("OpsFlowWebPolicy");
app.UseRateLimiter();
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();

if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHangfireDashboard("/hangfire", new DashboardOptions
    {
        Authorization = [new HangfireDashboardAuthFilter(app.Environment.IsDevelopment())]
    });

    RecurringJob.AddOrUpdate<SlaEvaluationJob>(
        "sla-evaluation",
        job => job.ExecuteAsync(CancellationToken.None),
        Cron.Minutely);

    RecurringJob.AddOrUpdate<RefreshTokenCleanupJob>(
        "refresh-token-cleanup",
        job => job.ExecuteAsync(CancellationToken.None),
        Cron.Daily(2));
}

app.MapHealthChecks("/health");

var apiV1 = app.MapGroup("/api/v1");

apiV1.MapGet("/health", (IDateTimeProvider clock, IConfiguration config) => Results.Ok(new
{
    status = "Healthy",
    service = "OpsFlow.API",
    version = "v1",
    cacheProvider = string.IsNullOrWhiteSpace(config.GetConnectionString("Redis")) ? "InMemory" : "Redis",
    utcNow = clock.UtcNow
}))
.WithName("GetApiHealth");

apiV1.MapAuthEndpoints();
apiV1.MapRbacEndpoints();
apiV1.MapOrganizationEndpoints();
apiV1.MapServiceCatalogEndpoints();
apiV1.MapTicketEndpoints();
apiV1.MapTicketActivityEndpoints();
apiV1.MapSlaEndpoints();
apiV1.MapWorkflowEndpoints();
apiV1.MapApprovalEndpoints();
apiV1.MapNotificationEndpoints();
apiV1.MapKnowledgeEndpoints();
apiV1.MapJobEndpoints();
apiV1.MapAiEndpoints();
apiV1.MapAnalyticsEndpoints();
apiV1.MapAuditEndpoints();

app.MapHub<NotificationsHub>("/hubs/notifications");

app.Run();

public partial class Program;
