using KanbanApp.Backend.Data;
using KanbanApp.Backend.Extensions;
using KanbanApp.Backend.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

namespace KanbanApp.Backend.Authorization;

public class BoardAccessHandler : AuthorizationHandler<BoardAccessRequirement>
{
    private readonly ApplicationDbContext _db;

    public BoardAccessHandler(ApplicationDbContext db)
    {
        _db = db;
    }

    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        BoardAccessRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true ||
            context.Resource is not HttpContext httpContext ||
            !int.TryParse(httpContext.GetRouteValue("boardId")?.ToString(), out var boardId))
            return;

        var userId = context.User.GetUserId();
        var hasAccess = await _db.BoardMembers
            .AnyAsync(m => m.BoardId == boardId
                           && m.UserId == userId
                           && (!requirement.OwnerOnly || m.Role == BoardRole.Owner));

        if (hasAccess) context.Succeed(requirement);
    }
}
