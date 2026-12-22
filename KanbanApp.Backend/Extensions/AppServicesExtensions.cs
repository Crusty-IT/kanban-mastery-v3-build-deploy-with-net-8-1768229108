using KanbanApp.Backend.Authorization;
using KanbanApp.Backend.Services;
using Microsoft.AspNetCore.Authorization;

namespace KanbanApp.Backend.Extensions;

public static class AppServicesExtensions
{
    public static IServiceCollection AddAppServices(this IServiceCollection services)
    {
        services.AddScoped<IBoardService, BoardService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICardService, CardService>();
        services.AddScoped<IColumnService, ColumnService>();
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<ITokenService, TokenService>();
        services.AddSingleton<ImageStorage>();

        services.AddAuthorizationBuilder()
            .AddPolicy(BoardPolicies.Member, policy => policy.AddRequirements(new BoardAccessRequirement(OwnerOnly: false)))
            .AddPolicy(BoardPolicies.Owner, policy => policy.AddRequirements(new BoardAccessRequirement(OwnerOnly: true)));
        services.AddScoped<IAuthorizationHandler, BoardAccessHandler>();

        return services;
    }
}
