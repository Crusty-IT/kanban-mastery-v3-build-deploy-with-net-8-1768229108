using KanbanApp.Backend.DTOs;
using KanbanApp.Backend.Models;

namespace KanbanApp.Backend.Services;

public interface ITokenService
{
    Task<AuthTokensDto> IssueAsync(ApplicationUser user);
    Task<AuthTokensDto?> RefreshAsync(string refreshToken);
    Task RevokeAsync(string refreshToken);
}
