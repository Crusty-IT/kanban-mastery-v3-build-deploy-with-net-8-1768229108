using KanbanApp.Backend.Models;

namespace KanbanApp.Backend.DTOs;

public record BoardDetailDto(
    int Id,
    string Name,
    string? Description,
    string Color,
    string? CoverImageUrl,
    string? CoverObjectPosition,
    DateTime CreatedAt,
    int? ProjectId,
    bool IsOwner,
    List<ColumnDto> Columns)
{
    public static BoardDetailDto From(Board board, bool isOwner) => new(
        board.Id, board.Name, board.Description, board.Color,
        board.CoverImageUrl, board.CoverObjectPosition, board.CreatedAt, board.ProjectId, isOwner,
        board.Columns.Select(ColumnDto.From).ToList());
}

public record ColumnDto(
    int Id,
    string Name,
    int Position,
    string Color,
    List<CardDto> Cards)
{
    public static ColumnDto From(Column column) => new(
        column.Id, column.Name, column.Position, column.Color,
        column.Cards.Select(CardDto.From).ToList());
}

public record CardDto(
    int Id,
    string Title,
    string? Description,
    int Position,
    int ColumnId,
    DateTime CreatedAt,
    string? AssignedToUserId,
    DateTime? DueDate,
    int? Priority,
    List<CardImageDto> Images)
{
    public static CardDto From(Card card) => new(
        card.Id, card.Title, card.Description, card.Position, card.ColumnId,
        card.CreatedAt, card.AssignedToUserId, card.DueDate, card.Priority,
        card.Images.Select(CardImageDto.From).ToList());
}

public record CardImageDto(
    int Id,
    string FileName,
    string Url,
    string ContentType,
    string? ObjectPosition,
    DateTime UploadedAt)
{
    public static CardImageDto From(CardImage image) => new(
        image.Id, image.FileName, image.Url, image.ContentType, image.ObjectPosition, image.UploadedAt);
}
