using Api.Common;
using Api.Features.Health;
using Api.Features.Leaderboards;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApiDefaults(builder.Configuration);
builder.Services.AddLeaderboards(builder.Configuration, builder.Environment);

var app = builder.Build();

app.Services.InitializeLeaderboardDb();

app.UseApiDefaults();

var api = app.MapGroup("/api");
api.MapHealthEndpoints();
api.MapLeaderboardEndpoints();

app.Run();

// Cho WebApplicationFactory trong integration test
public partial class Program;
