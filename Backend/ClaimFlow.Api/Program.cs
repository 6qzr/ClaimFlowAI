using ClaimFlow.Api;
using Microsoft.EntityFrameworkCore;
using ClaimFlow.Api.Repositories;
using ClaimFlow.Api.Services;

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
// Development stand-in for T1's sign-in: who the caller is comes from the server.
builder.Services.AddScoped<ICurrentCustomer, DevelopmentCustomer>();
// Uploaded documents live in a private folder, relative to the project ("uploads/" is git-ignored).
var storagePath = builder.Configuration["Documents:StoragePath"] ?? "uploads";
builder.Services.AddSingleton<IDocumentStorage>(
    new LocalDocumentStorage(Path.Combine(builder.Environment.ContentRootPath, storagePath)));
builder.Services.AddScoped<IDocumentRepository, DocumentRepository>();
builder.Services.AddScoped<DocumentService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseCors("WebApp");

app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
