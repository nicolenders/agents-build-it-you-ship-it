using Azure.Core;
using Azure.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;

namespace Tracker.Api.Data;

public static class Database
{
    /// <summary>The permission that Azure Database for PostgreSQL asks for.</summary>
    private static readonly TokenRequestContext AzureDatabase = new(["https://ossrdbms-aad.database.windows.net/.default"]);

    public static void AddDatabase(this IServiceCollection services, IConfiguration configuration)
    {
        var managedIdentity = configuration["Database:ManagedIdentityClientId"];
        if (managedIdentity is not null)
        {
            services.AddSingleton<TokenCredential>(
                new ManagedIdentityCredential(ManagedIdentityId.FromUserAssignedClientId(managedIdentity)));
        }

        services.AddDbContext<TrackerDb>((provider, options) =>
            options.UseNpgsql(provider.GetRequiredService<IConfiguration>().GetConnectionString("Tracker"), npgsql =>
            {
                if (managedIdentity is null)
                {
                    return;
                }

                // In Azure there is no password. A short-lived token takes its place.
                var credential = provider.GetRequiredService<TokenCredential>();
                npgsql.ConfigureDataSource(source => source.UsePeriodicPasswordProvider(
                    async (_, cancel) => (await credential.GetTokenAsync(AzureDatabase, cancel)).Token,
                    successRefreshInterval: TimeSpan.FromMinutes(30),
                    failureRefreshInterval: TimeSpan.FromSeconds(10)));
            }));

        // The keys of the sign-in cookie. In the database they survive a restart, and all copies of the application share them.
        services.AddDataProtection().SetApplicationName("tracker").PersistKeysToDbContext<TrackerDb>();
    }
}
