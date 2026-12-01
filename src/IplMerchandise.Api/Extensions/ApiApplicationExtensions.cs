using IplMerchandise.Api.Middleware;
using IplMerchandise.Infrastructure.CosmosDb;
using IplMerchandise.Infrastructure.Identity;

namespace IplMerchandise.Api.Extensions;

public static class ApiApplicationExtensions
{
    public static async Task InitializeApplicationAsync(this WebApplication app)
    {
        if (app.Configuration.GetValue("Startup:SeedIdentity", true))
        {
            using var scope = app.Services.CreateScope();
            var roleSeeder = scope.ServiceProvider.GetRequiredService<IdentityRoleSeeder>();
            await roleSeeder.SeedAsync();

            var adminSeeder = scope.ServiceProvider.GetRequiredService<IdentityAdminSeeder>();
            await adminSeeder.SeedAsync();
        }
        else
        {
            app.Logger.LogInformation("Startup:SeedIdentity is disabled; skipping Identity role and bootstrap administrator seeding.");
        }

        if (app.Configuration.GetValue("Startup:InitializeCosmosSchema", true))
        {
            await app.Services.GetRequiredService<CosmosDbInitializer>().InitializeAsync();
        }
        else
        {
            app.Logger.LogInformation("Startup:InitializeCosmosSchema is disabled; skipping Cosmos database and container initialization.");
        }

        if (app.Configuration.GetValue("Startup:SeedStarterCatalog", true))
        {
            await using var catalogScope = app.Services.CreateAsyncScope();
            await catalogScope.ServiceProvider.GetRequiredService<StarterCatalogSeeder>().SeedAsync();
        }
        else
        {
            app.Logger.LogInformation("Startup:SeedStarterCatalog is disabled; skipping Cosmos starter catalogue seeding.");
        }
    }

    public static WebApplication UseApiPipeline(this WebApplication app)
    {
        app.UseMiddleware<CorrelationIdMiddleware>();
        app.UseMiddleware<ApiExceptionMiddleware>();
        app.UseStatusCodePages();
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi();
            var contractPath = Path.Combine(AppContext.BaseDirectory, "openapi-v1.yaml");
            app.MapGet("/openapi/v1.yaml", () => Results.File(contractPath, "application/yaml"));
        }

        app.UseHttpsRedirection();
        app.UseCors("Frontend");
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            Predicate = _ => false
        });
        app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("ready")
        });

        return app;
    }
}
