using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Infrastructure.Persistence;
using MarketSimApi.Infrastructure.Persistence.Repositories;
using MarketSimApi.Infrastructure.Storage;

namespace MarketSimApi.Infrastructure;

public static class DependencyInjection
{
    #region - - - Methods - - -

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");

        services.AddDbContext<MarketSimDbContext>(options =>
            options.UseSqlServer(connectionString));

        // Expose the context through its abstraction, resolving the SAME scoped instance
        // (not a second context) so repositories share the unit of work.
        services.AddScoped<IMarketSimDbContext>(
            sp => sp.GetRequiredService<MarketSimDbContext>());

        // EF repositories — Infrastructure owns persistence implementations.
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<ISessionDefinitionRepository, SessionDefinitionRepository>();
        services.AddScoped<INewsEventRepository, NewsEventRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ISessionPortfolioRepository, SessionPortfolioRepository>();
        services.AddScoped<IPlayerOrderRepository, PlayerOrderRepository>();
        services.AddScoped<IChallengeRunRepository, ChallengeRunRepository>();

        // Uploaded art (backplates). Root is configurable ("ImageStore:Root"); the dev default
        // lives beside the API project (dotnet run's working directory), NOT in bin/, so files
        // survive rebuilds. Swap this registration for a blob-backed store in production.
        var _ImageRoot = configuration["ImageStore:Root"]
            ?? Path.Combine(Directory.GetCurrentDirectory(), "AppData", "backplates");
        services.AddSingleton<IImageStore>(new DiskImageStore(_ImageRoot));

        return services;
    }

    #endregion
}
