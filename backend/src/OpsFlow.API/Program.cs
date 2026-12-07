using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpsFlow.API.Authorization;
using OpsFlow.API.Endpoints;
using OpsFlow.API.Middleware;
using OpsFlow.Application;
using OpsFlow.Application.Common.Interfaces;
using OpsFlow.Infrastructure;
using OpsFlow.Infrastructure.Auth;
using OpsFlow.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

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
    });

builder.Services.AddAuthorization();
builder.Services.AddSingleton<IAuthorizationPolicyProvider, PermissionPolicyProvider>();
builder.Services.AddSingleton<IAuthorizationHandler, PermissionAuthorizationHandler>();

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? ["http://localhost:5173"];

builder.Services.AddCors(options =>
{
    options.AddPolicy("OpsFlowWebPolicy", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<OpsFlowDbContext>();
    await OpsFlowDbContextSeed.SeedAsync(db);
}

app.UseHttpsRedirection();
app.UseCors("OpsFlowWebPolicy");
app.UseAuthentication();
app.UseMiddleware<TenantResolutionMiddleware>();
app.UseAuthorization();

app.MapHealthChecks("/health");

var apiV1 = app.MapGroup("/api/v1");

apiV1.MapGet("/health", (IDateTimeProvider clock) => Results.Ok(new
{
    status = "Healthy",
    service = "OpsFlow.API",
    version = "v1",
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

app.Run();

public partial class Program;
