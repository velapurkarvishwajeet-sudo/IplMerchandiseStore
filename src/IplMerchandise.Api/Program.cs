using IplMerchandise.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.AddApiLogging();

builder.Services.AddApiServices(builder.Configuration, builder.Environment);
builder.Services.AddApplicationServices();
builder.Services.AddInfrastructureServices(builder.Configuration);
builder.Services.AddJwtAuthentication(builder.Configuration);

var app = builder.Build();

await app.InitializeApplicationAsync();

app.UseApiPipeline();
app.Run();
