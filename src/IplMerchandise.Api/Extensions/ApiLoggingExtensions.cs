using OpenTelemetry.Logs;
using OpenTelemetry.Resources;

namespace IplMerchandise.Api.Extensions;

public static class ApiLoggingExtensions
{
    public static WebApplicationBuilder AddApiLogging(this WebApplicationBuilder builder)
    {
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

        return builder;
    }
}
