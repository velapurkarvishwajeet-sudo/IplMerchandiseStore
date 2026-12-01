using IplMerchandise.Api.Extensions;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "O";
    options.UseUtcTimestamp = true;
});

if (builder.Configuration.GetValue("OpenTelemetry:Logging:Enabled", false))
{
    builder.Logging.AddOpenTelemetry(logging =>
    {
        logging.IncludeScopes = true;
        logging.IncludeFormattedMessage = true;
        logging.ParseStateValues = true;
        logging.SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(
            builder.Configuration["OpenTelemetry:ServiceName"] ?? "ipl-merchandise-api"));
        logging.AddOtlpExporter();
    });
}

builder.Services.AddApiServices(builder.Configuration, builder.Environment);
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);

var app = builder.Build();

await app.InitializeApplicationAsync();

app.UseApiPipeline();
app.Run();
