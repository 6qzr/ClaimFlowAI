using ClaimFlow.Api.Health;
using ClaimFlow.Modules.Administration;
using ClaimFlow.Modules.Documents;
using ClaimFlow.Modules.Identity;
using ClaimFlow.Modules.Incidents;
using ClaimFlow.Modules.Personnel;
using ClaimFlow.SharedKernel.Auth;
using ClaimFlow.SharedKernel.Business;
using ClaimFlow.SharedKernel.Modules;
using ClaimFlow.SharedKernel.Persistence;

var builder = WebApplication.CreateBuilder(args);

// The shared business tables migrate first: module tables have foreign keys to them (D9).
builder.Services.AddBusinessDatabase(builder.Configuration);

builder.Services.AddModules(builder.Configuration,
    new IdentityModule(),        // T1
    new IncidentsModule(),       // T2
    new DocumentsModule(),       // T3
    new PersonnelModule(),       // T4
    new AdministrationModule()); // T5

builder.Services.AddPlatformHealthChecks(builder.Configuration);

// One shared token service and a bearer-token check on every request (task 2.7, D5).
builder.Services.AddPlatformAuthentication(builder.Configuration, builder.Environment);

var app = builder.Build();

// Compose sets Database__MigrateOnStartup=true; each module migrates only its own schema (D9).
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
    await app.Services.MigrateModuleDatabasesAsync();

app.UseAuthentication();
app.UseAuthorization();

app.MapPlatformHealthChecks();
app.MapModules();

app.Run();
