using System.Reflection;
using FluentValidation;
using MarketSimApi.Application.Abstractions;
using MarketSimApi.Application.Behaviors;
using MarketSimApi.Application.Implementations;
using MarketSimApi.Application.Implementations.Repositories;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace MarketSimApi.Application;

public static class DependencyInjection
{
    #region - - - Methods - - -

    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        // Register all IRequestHandler / IPipelineBehavior in this assembly.
        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));

        // Register all FluentValidation validators in this assembly.
        services.AddValidatorsFromAssembly(assembly);

        // Plug validation into the MediatR pipeline (runs before every handler).
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));

        // Repositories (Application-surface implementations). They depend on
        // IMarketSimDbContext, which Infrastructure registers against the concrete context.
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<ISessionDefinitionRepository, SessionDefinitionRepository>();
        services.AddScoped<INewsEventRepository, NewsEventRepository>();
        services.AddScoped<IDateTime, DateTimeService>();
        services.AddScoped<IRefreshTokenService, RefreshTokenService>();
        services.AddScoped<IBase64HashedKeyGenerator, Base64HashedKeyGenerator>();
        services.AddScoped<IKeyHasher, KeyHasher>();
        services.AddScoped<IJwtTokenIssuer, JwtTokenIssuer>();
        services.AddScoped<IPasswordHasher, PasswordHasher>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<ISessionPortfolioRepository, SessionPortfolioRepository>();
        services.AddScoped<IPlayerOrderRepository, PlayerOrderRepository>();

        // Singletons on purpose: the session hub's background loops journal snapshots and
        // order rows long after the joining request's scope is gone, so each writer opens its
        // own scope per batch.
        services.AddSingleton<IPortfolioSnapshotWriter, PortfolioSnapshotWriter>();
        services.AddSingleton<IPlayerOrderWriter, PlayerOrderWriter>();
        services.AddSingleton<IUserActiveSessionRegistry, UserActiveSessionRegistry>();

        return services;
    }

    #endregion
}
