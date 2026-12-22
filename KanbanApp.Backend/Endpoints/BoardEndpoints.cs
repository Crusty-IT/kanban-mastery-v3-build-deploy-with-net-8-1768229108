using System.Security.Claims;
using KanbanApp.Backend.Authorization;
using KanbanApp.Backend.DTOs;
using KanbanApp.Backend.Extensions;
using KanbanApp.Backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace KanbanApp.Backend.Endpoints;

public static class BoardEndpoints
{
    public static void MapBoardEndpoints(this WebApplication app)
    {
        var boards = app.MapGroup("/api/boards").RequireAuthorization();

        boards.MapGet("/", async (IBoardService boardService, ClaimsPrincipal user) =>
            Results.Ok(await boardService.GetAllByUserAsync(user.GetUserId())));

        boards.MapPost("/", async (CreateBoardDto dto, IBoardService boardService, IProjectService projectService,
            ClaimsPrincipal user) =>
        {
            var nameError = ValidateName(dto.BoardName);
            if (nameError != null) return Results.BadRequest(nameError);

            var userId = user.GetUserId();
            if (dto.ProjectId is { } projectId && !await projectService.HasAccessAsync(projectId, userId))
                return Results.Forbid();

            var board = await boardService.CreateAsync(dto, userId);
            return Results.Created($"/api/boards/{board.Id}", board);
        });

        boards.MapGet("/{boardId}", async (int boardId, IBoardService boardService, ClaimsPrincipal user) =>
        {
            var board = await boardService.GetByIdAsync(boardId, user.GetUserId());
            return board == null ? Results.NotFound() : Results.Ok(board);
        }).RequireAuthorization(BoardPolicies.Member);

        boards.MapPut("/{boardId}", async (int boardId, UpdateBoardDto dto, IBoardService boardService) =>
        {
            var nameError = ValidateName(dto.Name);
            if (nameError != null) return Results.BadRequest(nameError);

            var board = await boardService.UpdateAsync(boardId, dto);
            return board == null ? Results.NotFound() : Results.Ok(board);
        }).RequireAuthorization(BoardPolicies.Owner);

        boards.MapDelete("/{boardId}", async (int boardId, IBoardService boardService) =>
            await boardService.DeleteAsync(boardId) ? Results.NoContent() : Results.NotFound())
            .RequireAuthorization(BoardPolicies.Owner);

        boards.MapPost("/{boardId}/cover", async (int boardId, IFormFile file, [FromQuery] string? position,
            IBoardService boardService) =>
        {
            var imageError = ImageUpload.Validate(file, position);
            if (imageError != null) return Results.BadRequest(imageError);

            var cover = await boardService.UpdateCoverAsync(boardId, file, ImageUpload.PositionOrDefault(position));
            return cover == null ? Results.NotFound() : Results.Ok(cover);
        }).DisableAntiforgery().RequireAuthorization(BoardPolicies.Owner);

        boards.MapDelete("/{boardId}/cover", async (int boardId, IBoardService boardService) =>
        {
            var cover = await boardService.UpdateCoverAsync(boardId, null, null);
            return cover == null ? Results.NotFound() : Results.NoContent();
        }).RequireAuthorization(BoardPolicies.Owner);

        boards.MapGet("/{boardId}/members", async (int boardId, IBoardService boardService) =>
            Results.Ok(await boardService.GetMembersAsync(boardId)))
            .RequireAuthorization(BoardPolicies.Member);

        boards.MapPost("/{boardId}/members", async (int boardId, InviteMemberDto dto, IBoardService boardService) =>
            await boardService.AddMemberAsync(boardId, dto.Email) switch
            {
                InviteResult.UserNotFound => Results.NotFound("User not found."),
                InviteResult.AlreadyMember => Results.Conflict("User is already a member of this board."),
                _ => Results.Ok(new { dto.Email, boardId })
            }).RequireAuthorization(BoardPolicies.Owner);
    }

    private static string? ValidateName(string? name) => RequestValidation.RequiredText(name, "Board name", 100);
}
