using Refugio.Infrastructure.Data;
using Refugio.Web.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddShelterServices(builder.Configuration, builder.Environment);

var app = builder.Build();

// Demo password only outside Production; a fresh Production DB requires Seed:ManagerPassword.
DatabaseInitializer.Initialize(app.Services,
    app.Configuration["Seed:ManagerPassword"] ?? (app.Environment.IsProduction() ? null : "shelter123"));

app.UseShelterPipeline();
app.MapShelterEndpoints();

app.Run();

public partial class Program { }