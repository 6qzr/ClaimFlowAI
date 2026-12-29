using ClaimFlow.Api;
using Microsoft.EntityFrameworkCore;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;
using ClaimFlow.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using System.Threading.RateLimiting;
using ClaimFlow.Api.Data;
using ClaimFlow.Api.Authentication;
using ClaimFlow.Api.Enums;
using Microsoft.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// PostgreSQL from docker compose; the connection string is a user secret (see README).
builder.Services.AddDbContext<ClaimFlowContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("ClaimFlow"))
           // Tables and columns in snake_case: IncidentFact.ClaimId -> incident_facts.claim_id
           .UseSnakeCaseNamingConvention());
builder.Services.AddHealthChecks().AddDbContextCheck<ClaimFlowContext>();
builder.Services.AddScoped<PersonnelService>();
builder.Services.AddScoped<EventService>();
builder.Services.AddScoped<MetricsService>();

// CORS: browsers may call the API only from the web app's own address(es).
// The list comes from configuration (appsettings.Development.json for local work),
// so each environment names its own origins and nothing is open to every site.
var webOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddPolicy("WebApp", policy => policy
        .WithOrigins(webOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));
builder.Services.AddScoped<IIncidentRepository, IncidentRepository>();
builder.Services.AddScoped<IncidentService>();
// T2 AI suggestion (BR-INC-08): the AI service's address comes from configuration (Ai:BaseUrl).
// 8 seconds, then the customer gets the normal list (docs/design/t2-incident-contracts.md).
builder.Services.AddScoped<ComponentSuggestionService>();
builder.Services.AddHttpClient<IComponentAdvisor, AiServiceAdvisor>(http =>
{
    http.BaseAddress = new Uri(builder.Configuration["Ai:BaseUrl"] ?? "http://localhost:8000");
    http.Timeout = TimeSpan.FromSeconds(8);
});
// T2 policy assistant (#191): the AI service answers from the clause index, 15 seconds at most.
builder.Services.AddScoped<PolicyAssistantService>();
builder.Services.AddHttpClient<IPolicyAdvisor, AiServicePolicyAdvisor>(http =>
{
    http.BaseAddress = new Uri(builder.Configuration["Ai:BaseUrl"] ?? "http://localhost:8000");
    http.Timeout = TimeSpan.FromSeconds(15);
});
// T1 sign-in: the clock (tests replace it), the development SMS and the OTP logic.
builder.Services.AddSingleton(TimeProvider.System);
// The development sender writes the code to the log, so it is only used in Development.
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IOtpSender, DevelopmentOtpSender>();
}
else
{
    builder.Services.AddSingleton<IOtpSender, NoSmsOtpSender>();
}
builder.Services.AddScoped<IIdentityRepository, IdentityRepository>();
builder.Services.AddScoped<IPolicyRepository, PolicyRepository>();
// T1 registry checks (BR-ID-05): mock licence and vehicle registries.
builder.Services.AddSingleton<IRegistryClient, MockRegistryClient>();
builder.Services.AddScoped<IdentityChecks>();
builder.Services.AddScoped<VerificationService>();
// T1 scoped access: who is calling (from the token) and the policies they may see.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CurrentSession>();
builder.Services.AddScoped<PolicyService>();
builder.Services.AddScoped<VehicleService>();
// The caller of the incident and document endpoints is the signed-in session ([SignedIn]).
builder.Services.AddScoped<SessionCustomer>();
builder.Services.AddScoped<ICurrentCustomer>(services => services.GetRequiredService<SessionCustomer>());
builder.Services.AddScoped<ICustomerVehicles>(services => services.GetRequiredService<SessionCustomer>());
// Uploaded documents live in a private folder, relative to the project ("uploads/" is git-ignored).
var storagePath = builder.Configuration["Documents:StoragePath"] ?? "uploads";
builder.Services.AddSingleton<IDocumentStorage>(
    new LocalDocumentStorage(Path.Combine(builder.Environment.ContentRootPath, storagePath)));
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<DocumentService>();
builder.Services.AddSingleton<PersonnelDemoRepository>();
builder.Services.AddScoped<PersonnelTransitionService>();
builder.Services.AddScoped<PersonnelWorkflowService>();
builder.Services.AddScoped<ISubmissionRepository, SubmissionRepository>();
builder.Services.AddScoped<SubmissionService>();
builder.Services.AddScoped<CustomerClaimStatusService>();
builder.Services.AddScoped<IPersonnelRepository, PersonnelRepository>();
builder.Services.AddScoped<PersonnelClaimDetailsRepository>();
builder.Services.AddScoped<DepartmentClaimDetailsRepository>();
builder.Services.AddScoped<IPasswordHasher<StaffCredential>,PasswordHasher<StaffCredential>>();
builder.Services.AddScoped<StaffAuthenticationService>();
builder.Services.AddScoped<DepartmentDecisionService>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;

    // Policy questions cost a model call each: 10 a minute per session (the bearer token).
    options.AddPolicy("policy-questions", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: context.Request.Headers.Authorization.ToString(),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));

    options.AddPolicy("staff-login", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey:
                context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 5,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
                AutoReplenishment = true
            }));
});

AppContext.SetSwitch(
    "Microsoft.AspNetCore.Authentication.SuppressAutoDefaultScheme",
    true);

builder.Services.AddAuthentication()
    .AddScheme<
        AuthenticationSchemeOptions,
        StaffAuthenticationHandler>(
        StaffAuthenticationHandler.SchemeName,
        options => { });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("StaffAccess", policy =>
    {
        policy.AddAuthenticationSchemes(
            StaffAuthenticationHandler.SchemeName);

        policy.RequireAuthenticatedUser();
    });

    options.AddPolicy("SupervisorAccess", policy =>
    {
        policy.AddAuthenticationSchemes(
            StaffAuthenticationHandler.SchemeName);

        policy.RequireAuthenticatedUser();

        policy.RequireRole(
            PersonnelRoles.Supervisor,
            PersonnelRoles.SeniorSupervisor);
    });

    options.AddPolicy("AdministratorAccess", policy =>
    {
        policy.AddAuthenticationSchemes(
            StaffAuthenticationHandler.SchemeName);

        policy.RequireAuthenticatedUser();

        policy.RequireRole(PersonnelRoles.Administrator);
    });
});
var app = builder.Build();

if (app.Configuration.GetValue<bool>("ProvisionStaff"))
{
    if (!app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException(
            "Staff provisioning is restricted to Development.");
    }

    using var scope = app.Services.CreateScope();

    var db = scope.ServiceProvider
        .GetRequiredService<ClaimFlowContext>();

    var hasher = scope.ServiceProvider
        .GetRequiredService<
            IPasswordHasher<StaffCredential>>();

      var administrator = app.Configuration.GetValue<bool>(
        "ProvisionAdministrator");

     var departmentCode =
     app.Configuration["ProvisionDepartment"];

   await DevelopmentStaffProvisioner.CreateAsync(
    db, hasher, administrator, departmentCode);

    return;
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    // /openapi/v1.json: every endpoint, generated by .NET from the controllers.
    app.MapOpenApi();
    // /swagger: the Swagger UI page to browse and try that document (development only).
    // Only the UI package is used; the document itself still comes from .NET above.
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "ClaimFlow API v1"));
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseCors("WebApp");

app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program { }
