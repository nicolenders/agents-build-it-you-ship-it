using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using OpenTelemetry;
using OpenTelemetry.Trace;
using Tracker.Api.Access;
using Tracker.Api.Activities;
using Tracker.Api.Data;
using Tracker.Api.KeyFigures;
using Tracker.Api.People;
using Tracker.Api.Common;

var builder = WebApplication.CreateBuilder(args);
var demo = AccessRules.UseDemoSignIn(builder.Configuration, builder.Environment);

builder.WebHost.ConfigureKestrel(kestrel => kestrel.AddServerHeader = false);
if (!builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders().AddJsonConsole(options => options.UseUtcTimestamp = true);
}

builder.Services.AddDbContext<TrackerDb>((services, options) =>
    options.UseNpgsql(services.GetRequiredService<IConfiguration>().GetConnectionString("Tracker")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<Calendar>();
builder.Services.AddScoped<PersonDirectory>();
builder.Services.AddScoped<ActivityDirectory>();
builder.Services.AddScoped<DemoData>();
builder.Services.AddAccess();
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();
builder.Services.ConfigureHttpJsonOptions(options =>
{
    // A number is a number. Without this, the contract would allow "72" as well as 72.
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
});

// Traces and logs are sent only if somebody has named a place for them.
if (builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"] is not null)
{
    builder.Services.AddOpenTelemetry()
        .WithTracing(traces => traces.AddAspNetCoreInstrumentation().AddNpgsql())
        .UseOtlpExporter();
}

var app = builder.Build();

app.UseExceptionHandler(error => error.Run(async context =>
{
    // A body that is not valid JSON, or has the wrong type, is the fault of the client.
    var bad = context.Features.Get<IExceptionHandlerFeature>()?.Error as BadHttpRequestException;
    context.Response.StatusCode = bad?.StatusCode ?? StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(Failures.Of(bad is null ? "request.failed" : "request.invalid"));
}));
app.Use((context, next) =>
{
    var headers = context.Response.Headers;
    headers.ContentSecurityPolicy = "default-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'";
    headers.XContentTypeOptions = "nosniff";
    headers["Referrer-Policy"] = "no-referrer";
    return next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health/live").AllowAnonymous();
app.MapGet("/health/ready", async (TrackerDb db, CancellationToken cancel) =>
    await db.Database.CanConnectAsync(cancel)
        ? Results.Ok()
        : Results.StatusCode(StatusCodes.Status503ServiceUnavailable)).AllowAnonymous().ExcludeFromDescription();
app.MapOpenApi().AllowAnonymous();

var api = app.MapGroup("/api");
api.MapSession();
api.MapPeople();
api.MapActivities();
api.MapKeyFigures();
if (demo)
{
    api.MapDemoSignIn();
}

api.MapFallback(() => Failures.NotFound()).AllowAnonymous().ExcludeFromDescription();
app.MapFallbackToFile("index.html").AllowAnonymous();

if (builder.Configuration.GetValue<bool>("Database:MigrateOnStart"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<TrackerDb>().Database.MigrateAsync();
    if (demo)
    {
        await scope.ServiceProvider.GetRequiredService<DemoData>().AddIfEmptyAsync(CancellationToken.None);
    }
}

await app.RunAsync();
