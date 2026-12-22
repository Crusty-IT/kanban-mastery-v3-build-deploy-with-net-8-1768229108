using KanbanApp.Backend.Models;

namespace KanbanApp.Backend.DTOs;

public record ProjectDto(
    int Id,
    string Name,
    string? Description,
    string Color,
    string? CoverImageUrl,
    string? CoverObjectPosition,
    DateTime CreatedAt,
    bool IsOwner)
{
    public static ProjectDto From(Project project, string userId) => new(
        project.Id, project.Name, project.Description, project.Color,
        project.CoverImageUrl, project.CoverObjectPosition, project.CreatedAt, project.OwnerId == userId);
}

public record ProjectDetailDto(
    int Id,
    string Name,
    string? Description,
    string Color,
    string? CoverImageUrl,
    string? CoverObjectPosition,
    DateTime CreatedAt,
    bool IsOwner,
    List<BoardSummaryDto> Boards)
{
    public static ProjectDetailDto From(Project project, string userId) => new(
        project.Id, project.Name, project.Description, project.Color,
        project.CoverImageUrl, project.CoverObjectPosition, project.CreatedAt, project.OwnerId == userId,
        project.Boards.Select(BoardSummaryDto.From).ToList());
}
