using Api.Common;
using Api.Features.Health;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiDefaults(builder.Configuration);

var app = builder.Build();

app.UseApiDefaults();

var api = app.MapGroup("/api");
api.MapHealthEndpoints();

app.Run();

// Cho WebApplicationFactory trong integration test
public partial class Program;
