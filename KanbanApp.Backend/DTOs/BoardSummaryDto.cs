using KanbanApp.Backend.Models;

namespace KanbanApp.Backend.DTOs;

public record BoardSummaryDto(
    int Id,
    string Name,
    string? Description,
    string Color,
    string? CoverImageUrl,
    string? CoverObjectPosition,
    DateTime CreatedAt,
    int? ProjectId)
{
    public static BoardSummaryDto From(Board board) => new(
        board.Id, board.Name, board.Description, board.Color,
        board.CoverImageUrl, board.CoverObjectPosition, board.CreatedAt, board.ProjectId);
}
