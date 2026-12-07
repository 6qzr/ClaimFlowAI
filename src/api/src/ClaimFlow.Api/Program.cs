using ClaimFlow.Api.Health;
using ClaimFlow.Modules.Administration;
using ClaimFlow.Modules.Documents;
using ClaimFlow.Modules.Identity;
using ClaimFlow.Modules.Incidents;
using ClaimFlow.Modules.Personnel;
using ClaimFlow.SharedKernel.Modules;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddModules(builder.Configuration,
    new IdentityModule(),        // T1
    new IncidentsModule(),       // T2
    new DocumentsModule(),       // T3
    new PersonnelModule(),       // T4
    new AdministrationModule()); // T5

builder.Services.AddPlatformHealthChecks(builder.Configuration);

var app = builder.Build();

app.MapPlatformHealthChecks();
app.MapModules();

app.Run();
