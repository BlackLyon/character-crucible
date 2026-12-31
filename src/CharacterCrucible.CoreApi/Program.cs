using Asp.Versioning;

using CharacterCrucible.CoreApi.Modules.Rulesets.Application;
using CharacterCrucible.CoreApi.Modules.Rulesets.Application.Interfaces;
using CharacterCrucible.CoreApi.Modules.Rulesets.Authorization;
using CharacterCrucible.CoreApi.Persistence;

using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddControllers();

// Fail at startup, not on the first request. UseNpgsql(null) builds without complaint and the
// host starts clean, so a missing setting surfaced as "The ConnectionString property has not
// been initialized" from whichever endpoint happened to be hit first — naming no key, no
// environment and no context.
var connectionString = builder.Configuration.GetConnectionString("CharacterCrucible")
    ?? throw new InvalidOperationException(
        "ConnectionStrings:CharacterCrucible is not configured. Set it in " +
        "appsettings.Development.json locally, or the ConnectionStrings__CharacterCrucible " +
        "environment variable when deployed.");

// Migrations are applied explicitly, never on startup.
builder.Services.AddDbContext<CharacterCrucibleDbContext>(options => options
    .UseCharacterCrucibleDatabase(connectionString));

// The database check tests for PENDING MIGRATIONS, not just connectivity. CanConnectAsync --
// what AddDbContextCheck does by default -- returns true against a connected but unmigrated
// database, so the default would report healthy on an empty schema while every query failed
// with "relation does not exist".
builder.Services.AddHealthChecks()
    .AddDbContextCheck<CharacterCrucibleDbContext>(
        "database",
        customTestQuery: async (db, ct) => !(await db.Database.GetPendingMigrationsAsync(ct)).Any());

builder.Services.AddScoped<ISnapshotService, SnapshotService>();
builder.Services.AddApiVersioning(options =>
    options.ApiVersionReader = new UrlSegmentApiVersionReader()).AddMvc();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(builder.Configuration, "AzureAd");

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.SnapshotsRead, policy =>
        policy.RequireRole(AppRoles.SnapshotsRead))
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAssertion(_ => false).Build());

builder.Services.AddProblemDetails(options =>
    options.CustomizeProblemDetails = ctx =>
    {
        var code = ctx.HttpContext.Response.StatusCode;
        if (code is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden)
        {
            ctx.ProblemDetails.Title = code == StatusCodes.Status401Unauthorized ? "Authentication required" : "Access denied";
            ctx.ProblemDetails.Detail = code == StatusCodes.Status401Unauthorized ? "Failed to authenticate. A valid bearer token for this API is required." : "You are not authorized to access this resource.";
        }
    });

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseAuthentication();
app.UseAuthorization();

// No UseHttpsRedirection: TLS terminates at the ingress in Container Apps,
// and redirecting inside the container causes loops.

// Liveness and readiness are split deliberately. /health keeps the meaning it had before this
// service had a database — "the process is up" — so a database blip does not pull every replica
// out of rotation. /health/ready includes the database, and is what a deployment gate or an
// alert should watch.
app.MapHealthChecks("/health", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready").AllowAnonymous();

app.MapControllers();

app.Run();

// Exposed so WebApplicationFactory<Program> can boot the app in integration tests.
public partial class Program;
