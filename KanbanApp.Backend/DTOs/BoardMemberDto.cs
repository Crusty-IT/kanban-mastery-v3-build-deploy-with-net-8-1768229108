namespace KanbanApp.Backend.DTOs;

public record BoardMemberDto(string UserId, string? Email, string? UserName, string? ProfilePictureUrl, string Role);
