using DebugOman.Application;
using DebugOman.Infrastructure;
using DebugOman.Web;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, _, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration));

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddWeb(builder.Configuration, builder.Environment);

var app = builder.Build();

app.UseWebPipeline();

try
{
    Log.Information("DebugOman starting up");
    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "DebugOman terminated unexpectedly");
    throw;
}
finally
{
    await Log.CloseAndFlushAsync();
}
