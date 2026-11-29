using IplMerchandise.Api.HealthChecks;

namespace IplMerchandise.Api.Extensions;

public static class ApiServiceExtensions
{
    public static IServiceCollection AddApiServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ??
            (environment.IsDevelopment() ? ["http://localhost:5173"] : []);

        services.AddControllers();
        services.AddCors(options => options.AddPolicy("Frontend", policy =>
        {
            if (allowedOrigins.Length > 0)
                policy.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod();
        }));
        services.AddApiOpenApi();
        services.AddProblemDetails();
        services.AddHealthChecks()
            .AddCheck<BusinessDependencyHealthCheck>("business-dependencies", tags: ["ready"]);

        return services;
    }
}
