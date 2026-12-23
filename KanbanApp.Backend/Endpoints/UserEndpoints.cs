using System.Security.Claims;
using KanbanApp.Backend.DTOs;
using KanbanApp.Backend.Extensions;
using KanbanApp.Backend.Services;

namespace KanbanApp.Backend.Endpoints;

public static class UserEndpoints
{
    public static void MapUserEndpoints(this WebApplication app)
    {
        var me = app.MapGroup("/api/users/me").RequireAuthorization();

        me.MapGet("/", async (ClaimsPrincipal user, IUserService userService) =>
            ToResult(await userService.GetUserProfileAsync(user.GetUserId())));

        me.MapPut("/", async (UpdateProfileDto dto, ClaimsPrincipal user, IUserService userService) =>
            ToResult(await userService.UpdateBioAsync(user.GetUserId(), dto.Bio)));

        me.MapDelete("/", async (ClaimsPrincipal user, IUserService userService) =>
            await userService.DeleteAccountAsync(user.GetUserId()) ? Results.NoContent() : Results.NotFound());

        me.MapPost("/avatar", async (IFormFile file, ClaimsPrincipal user, IUserService userService) =>
        {
            var imageError = ImageUpload.Validate(file);
            return imageError != null
                ? Results.BadRequest(imageError)
                : ToResult(await userService.UpdateAvatarAsync(user.GetUserId(), file));
        }).DisableAntiforgery();
    }

    private static IResult ToResult(UserProfileDto? profile)
        => profile == null ? Results.NotFound() : Results.Ok(profile);
}
