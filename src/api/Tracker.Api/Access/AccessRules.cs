using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Tracker.Api.Data;
using Tracker.Api.People;
using Tracker.Api.Common;

namespace Tracker.Api.Access;

public sealed record SessionResponse(Guid PersonId, string Name, Role Role, DateOnly Today, string ThisMonth);

public sealed record DemoPersonResponse(Guid Id, string Name, Role Role);

public sealed record SignInRequest(Guid PersonId);

/// <summary>Who may do what. The demo sign-in and its limits are described in ADR-003.</summary>
public static class AccessRules
{
    public const string CanEdit = "contributor or lead";
    public const string IsLead = "lead";

    /// <summary>Environments where anybody may choose a person without a password.</summary>
    private static readonly string[] DemoEnvironments = ["Development", "Demo"];

    public static bool UseDemoSignIn(IConfiguration configuration, IHostEnvironment environment)
    {
        if (!configuration.GetValue<bool>("DemoSignIn:Enabled"))
        {
            return false;
        }

        return DemoEnvironments.Contains(environment.EnvironmentName, StringComparer.OrdinalIgnoreCase)
            ? true
            : throw new InvalidOperationException(
                $"The demo sign-in must not run in the environment '{environment.EnvironmentName}'. "
                + "Remove the setting DemoSignIn:Enabled. See docs/adr/003-sign-in.md.");
    }

    public static void AddAccess(this IServiceCollection services)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
        {
            options.Cookie.Name = "tracker";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            // This is an API: answer with a status instead of a redirect to a sign-in page.
            options.Events.OnRedirectToLogin = c => Refuse(c, StatusCodes.Status401Unauthorized, "access.signInRequired");
            options.Events.OnRedirectToAccessDenied = c => Refuse(c, StatusCodes.Status403Forbidden, "access.forbidden");
        });
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(CanEdit, policy => policy.RequireRole(nameof(Role.Contributor), nameof(Role.Lead)))
            .AddPolicy(IsLead, policy => policy.RequireRole(nameof(Role.Lead)));
    }

    private static Task Refuse(RedirectContext<CookieAuthenticationOptions> context, int status, string code)
    {
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(Failures.Of(code));
    }

    public static Guid PersonId(this ClaimsPrincipal user) =>
        Guid.Parse(user.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public static void MapSession(this IEndpointRouteBuilder api)
    {
        api.MapGet("/session", (ClaimsPrincipal user, Calendar calendar) =>
            new SessionResponse(
                user.PersonId(),
                user.Identity!.Name!,
                Enum.Parse<Role>(user.FindFirstValue(ClaimTypes.Role)!),
                calendar.Today,
                Calendar.Write(calendar.ThisMonth)))
            .WithName("GetSession");

        api.MapDelete("/session", async (HttpContext http) =>
        {
            await http.SignOutAsync();
            return TypedResults.NoContent();
        }).WithName("SignOut");
    }

    public static void MapDemoSignIn(this IEndpointRouteBuilder api)
    {
        var demo = api.MapGroup("/demo").AllowAnonymous();

        demo.MapGet("/people", async (TrackerDb db, CancellationToken cancel) =>
            await db.People.OrderBy(p => p.Name)
                .Select(p => new DemoPersonResponse(p.Id, p.Name, p.Role)).ToListAsync(cancel))
            .WithName("ListDemoPeople");

        demo.MapPost("/session", async Task<Results<NoContent, NotFound<ErrorResponse>>> (
            SignInRequest request, TrackerDb db, HttpContext http, CancellationToken cancel) =>
        {
            var person = await db.People.SingleOrDefaultAsync(p => p.Id == request.PersonId, cancel);
            if (person is null)
            {
                return Failures.NotFound();
            }

            var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, person.Id.ToString()),
                    new Claim(ClaimTypes.Name, person.Name),
                    new Claim(ClaimTypes.Role, person.Role.ToString()),
                ],
                CookieAuthenticationDefaults.AuthenticationScheme);
            await http.SignInAsync(new ClaimsPrincipal(identity));
            return TypedResults.NoContent();
        }).WithName("DemoSignIn");

        // Browsers do not send a custom header to another site without asking first,
        // so a foreign page cannot trigger this.
        demo.MapPost("/reset", async Task<Results<NoContent, BadRequest<ErrorResponse>>> (
            HttpRequest request, DemoData data, CancellationToken cancel) =>
        {
            if (!request.Headers.ContainsKey("X-Demo-Reset"))
            {
                return TypedResults.BadRequest(Failures.Of("request.invalid"));
            }

            await data.ResetAsync(cancel);
            return TypedResults.NoContent();
        }).WithName("ResetDemoData");
    }
}
