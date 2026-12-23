using KanbanApp.Backend.Extensions;
using KanbanApp.Backend.Services;
using Microsoft.AspNetCore.Authorization;

namespace KanbanApp.Backend.Authorization;

public class BoardAccessHandler : AuthorizationHandler<BoardAccessRequirement>
{
    private readonly IBoardService _boardService;

    public BoardAccessHandler(IBoardService boardService)
    {
        _boardService = boardService;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        BoardAccessRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true ||
            context.Resource is not HttpContext httpContext ||
            !int.TryParse(httpContext.GetRouteValue("boardId")?.ToString(), out var boardId))
            return;

        if (await _boardService.HasAccessAsync(boardId, context.User.GetUserId(), requirement.OwnerOnly))
            context.Succeed(requirement);
    }
}
