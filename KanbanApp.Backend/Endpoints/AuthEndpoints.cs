using KanbanApp.Backend.DTOs;
using KanbanApp.Backend.Extensions;
using KanbanApp.Backend.Models;
using KanbanApp.Backend.Services;
using Microsoft.AspNetCore.Identity;

namespace KanbanApp.Backend.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        app.MapPost("/register", async (RegisterRequest request, UserManager<ApplicationUser> userManager) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return Results.BadRequest(new { message = "Email and password are required." });

            var userName = string.IsNullOrWhiteSpace(request.UserName)
                ? request.Email.Split('@')[0]
                : request.UserName;

            var user = new ApplicationUser { UserName = userName, Email = request.Email };
            var result = await userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
                return Results.BadRequest(new { message = string.Join(", ", result.Errors.Select(e => e.Description)) });

            return Results.Ok(new { message = "User created successfully." });
        }).RequireRateLimiting(AuthExtensions.RateLimitPolicy);

        app.MapPost("/login", async (LoginRequest request, UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager, ITokenService tokenService) =>
        {
            if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.Password))
                return Results.BadRequest(new { message = "Email and password are required." });

            var user = await userManager.FindByEmailAsync(request.Email);
            if (user == null)
                return Results.Unauthorized();

            var result = await signInManager.CheckPasswordSignInAsync(user, request.Password, false);
            if (!result.Succeeded)
                return Results.Unauthorized();

            return Results.Ok(await tokenService.IssueAsync(user));
        }).RequireRateLimiting(AuthExtensions.RateLimitPolicy);

        app.MapPost("/api/auth/refresh", async (RefreshRequest request, ITokenService tokenService) =>
        {
            var tokens = await tokenService.RefreshAsync(request.RefreshToken);
            return tokens == null ? Results.Unauthorized() : Results.Ok(tokens);
        });

        app.MapPost("/api/auth/logout", async (RefreshRequest request, ITokenService tokenService) =>
        {
            await tokenService.RevokeAsync(request.RefreshToken);
            return Results.Ok(new { message = "Logged out." });
        }).RequireAuthorization();
    }
}
