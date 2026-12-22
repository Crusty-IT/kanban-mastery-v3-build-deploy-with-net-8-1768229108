using System.Security.Claims;
using KanbanApp.Backend.Authorization;
using KanbanApp.Backend.DTOs;
using KanbanApp.Backend.Extensions;
using KanbanApp.Backend.Services;
using Microsoft.AspNetCore.Mvc;

namespace KanbanApp.Backend.Endpoints;

public static class CardEndpoints
{
    public static void MapCardEndpoints(this WebApplication app)
    {
        var cards = app.MapGroup("/api/boards/{boardId}/cards")
            .RequireAuthorization(BoardPolicies.Member);

        cards.MapPost("/", async (int boardId, CreateCardDto dto, ICardService cardService, ClaimsPrincipal user) =>
        {
            var titleError = ValidateTitle(dto.Title);
            if (titleError != null) return Results.BadRequest(titleError);

            var card = await cardService.CreateAsync(boardId, dto, user.GetUserId());
            return card == null
                ? Results.BadRequest("Column not found.")
                : Results.Created($"/api/boards/{boardId}/cards/{card.Id}", card);
        });

        cards.MapPut("/{cardId}", async (int boardId, int cardId, UpdateCardDto dto, ICardService cardService,
            IBoardService boardService, ClaimsPrincipal user) =>
        {
            var titleError = ValidateTitle(dto.Title);
            if (titleError != null) return Results.BadRequest(titleError);

            if (!string.IsNullOrEmpty(dto.AssignedToUserId) &&
                !await boardService.IsMemberAsync(boardId, dto.AssignedToUserId))
                return Results.BadRequest("Assigned user is not a board member.");

            var card = await cardService.UpdateAsync(boardId, cardId, dto, user.GetUserId());
            return card == null ? Results.NotFound() : Results.Ok(card);
        });

        cards.MapDelete("/{cardId}", async (int boardId, int cardId, ICardService cardService, ClaimsPrincipal user) =>
            await cardService.DeleteAsync(boardId, cardId, user.GetUserId()) ? Results.NoContent() : Results.NotFound());

        cards.MapPut("/{cardId}/assign", async (int boardId, int cardId, AssignCardDto dto,
            ICardService cardService, IBoardService boardService, ClaimsPrincipal user) =>
        {
            if (!await boardService.IsMemberAsync(boardId, dto.UserId))
                return Results.BadRequest("User is not a board member.");

            var card = await cardService.AssignCardAsync(boardId, cardId, dto.UserId, user.GetUserId());
            return card == null ? Results.NotFound() : Results.Ok(card);
        });

        cards.MapGet("/search", async (int boardId, string q, ICardService cardService) =>
            string.IsNullOrWhiteSpace(q)
                ? Results.BadRequest("Query cannot be empty.")
                : Results.Ok(await cardService.SearchAsync(boardId, q)));

        cards.MapPost("/{cardId}/images", async (int boardId, int cardId, IFormFile file, [FromQuery] string? position,
            ICardService cardService, ClaimsPrincipal user) =>
        {
            var imageError = ImageUpload.Validate(file, position);
            if (imageError != null) return Results.BadRequest(imageError);

            var image = await cardService.AddImageAsync(
                boardId, cardId, file, ImageUpload.PositionOrDefault(position), user.GetUserId());
            return image == null
                ? Results.NotFound()
                : Results.Created($"/api/boards/{boardId}/cards/{cardId}/images/{image.Id}", image);
        }).DisableAntiforgery();

        cards.MapDelete("/{cardId}/images/{imageId}", async (int boardId, int cardId, int imageId, ICardService cardService) =>
            await cardService.DeleteImageAsync(boardId, cardId, imageId) ? Results.NoContent() : Results.NotFound());
    }

    private static string? ValidateTitle(string? title) => RequestValidation.RequiredText(title, "Title", 200);
}
