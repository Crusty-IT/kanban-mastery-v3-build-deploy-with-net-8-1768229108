using System.Security.Claims;
using KanbanApp.Backend.Authorization;
using KanbanApp.Backend.DTOs;
using KanbanApp.Backend.Extensions;
using KanbanApp.Backend.Services;

namespace KanbanApp.Backend.Endpoints;

public static class ColumnEndpoints
{
    public static void MapColumnEndpoints(this WebApplication app)
    {
        var columns = app.MapGroup("/api/boards/{boardId}/columns")
            .RequireAuthorization(BoardPolicies.Member);

        columns.MapPost("/", async (int boardId, CreateColumnDto dto, IColumnService columnService) =>
        {
            var nameError = ValidateName(dto.Name);
            if (nameError != null) return Results.BadRequest(nameError);

            var column = await columnService.CreateAsync(boardId, dto);
            return Results.Created($"/api/boards/{boardId}/columns/{column.Id}", column);
        });

        columns.MapPut("/{columnId}", async (int boardId, int columnId, UpdateColumnDto dto, IColumnService columnService,
            ClaimsPrincipal user) =>
        {
            var nameError = ValidateName(dto.Name);
            if (nameError != null) return Results.BadRequest(nameError);

            var column = await columnService.UpdateAsync(boardId, columnId, dto, user.GetUserId());
            return column == null ? Results.NotFound() : Results.Ok(column);
        });

        columns.MapDelete("/{columnId}/cards", async (int boardId, int columnId, IColumnService columnService) =>
            await columnService.ClearCardsAsync(boardId, columnId) ? Results.NoContent() : Results.NotFound());

        columns.MapDelete("/{columnId}", async (int boardId, int columnId, IColumnService columnService) =>
            await columnService.DeleteAsync(boardId, columnId) switch
            {
                ColumnDeleteResult.NotFound => Results.NotFound(),
                ColumnDeleteResult.HasCards => Results.BadRequest("Cannot delete column with existing cards."),
                _ => Results.NoContent()
            });
    }

    private static string? ValidateName(string? name) => RequestValidation.RequiredText(name, "Column name", 100);
}
