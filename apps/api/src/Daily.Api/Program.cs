using Daily.Api;
using Daily.Application;
using Daily.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
});

var config = AppConfigLoader.Load(builder.Configuration, builder.Environment.ContentRootPath);
builder.Services.AddSingleton(config);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<OpenCodeTransport>();
builder.Services.AddSingleton<ICollectGate, CollectGate>();
builder.Services.AddSingleton<ISnapshotStore>(_ => new SqliteSnapshotStore(config.SqlitePath));
builder.Services.AddSingleton<IOpenCodeClient>(sp =>
    new HttpOpenCodeClient(
        sp.GetRequiredService<OpenCodeTransport>(),
        config.OpenCodeDataUrl,
        TimeSpan.FromSeconds(config.TimeoutSeconds)));
builder.Services.AddSingleton<CollectOpenCode>();
builder.Services.AddSingleton<SnapshotQueries>();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.Never;
});
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.WithOrigins(config.CorsOrigin).AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();
app.UseMiddleware<RequestIdMiddleware>();
app.UseCors();
app.Services.GetRequiredService<ISnapshotStore>().Initialize();
app.MapOpenCodeEndpoints();
app.Run();

public partial class Program;
