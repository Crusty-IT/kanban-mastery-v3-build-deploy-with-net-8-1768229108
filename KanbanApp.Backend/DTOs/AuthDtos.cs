namespace KanbanApp.Backend.DTOs;

public record RegisterRequest(string Email, string Password, string? UserName = null);

public record LoginRequest(string Email, string Password);

public record RefreshRequest(string RefreshToken);

public record AuthTokensDto(string AccessToken, string RefreshToken);
